using Microsoft.EntityFrameworkCore;
using MyHybridApp2.Application.Abstractions;
using MyHybridApp2.Contracts.Schools;
using MyHybridApp2.Domain.Schools;

namespace MyHybridApp2.Application.Schools;

public sealed class ParentChildService(IAppDbContext db) : IParentChildService
{
    public async Task<IReadOnlyList<ParentChildResponse>> GetChildrenAsync(
        string identitySubject,
        CancellationToken cancellationToken) =>
        await (
            from assignment in db.ParentStudentAssignments.AsNoTracking()
            join student in db.Students.AsNoTracking() on assignment.StudentId equals student.Id
            where assignment.IdentitySubject == identitySubject
            orderby student.Name
            select new ParentChildResponse(student.Id, student.Name))
        .ToListAsync(cancellationToken);

    public async Task<ParentChildProfileResponse?> GetChildProfileAsync(
        string identitySubject,
        Guid studentId,
        CancellationToken cancellationToken)
    {
        var child = await (
            from student in db.Students.AsNoTracking()
            join section in db.Sections.AsNoTracking() on student.SectionId equals section.Id
            join school in db.Schools.AsNoTracking() on section.SchoolId equals school.Id
            where student.Id == studentId
                && db.ParentStudentAssignments.AsNoTracking().Any(assignment =>
                    assignment.IdentitySubject == identitySubject && assignment.StudentId == student.Id)
            select new
            {
                student.Id,
                student.Name,
                student.StudentNumber,
                SchoolName = school.Name,
                SectionName = section.Name,
                HealthProfile = student.HealthProfile == null
                    ? null
                    : new ChildHealthProfileResponse(
                        student.HealthProfile.BloodType,
                        student.HealthProfile.Allergies,
                        student.HealthProfile.MedicalConditions,
                        student.HealthProfile.Medications,
                        student.HealthProfile.PhysicianName,
                        student.HealthProfile.PhysicianPhoneNumber,
                        student.HealthProfile.Notes),
                SchoolCard = student.SchoolCard == null
                    ? null
                    : new ChildSchoolCardResponse(
                        student.SchoolCard.IsIssued,
                        student.SchoolCard.CardNumber,
                        student.SchoolCard.IssuedOn,
                        student.SchoolCard.ExpiresOn,
                        student.SchoolCard.DocumentStorageKey != null)
            })
        .SingleOrDefaultAsync(cancellationToken);

        if (child is null)
        {
            return null;
        }

        var parents = await (
            from assignment in db.ParentStudentAssignments.AsNoTracking()
            join parentProfile in db.ParentProfiles.AsNoTracking()
                on assignment.IdentitySubject equals parentProfile.IdentitySubject into parentProfiles
            from parentProfile in parentProfiles.DefaultIfEmpty()
            where assignment.StudentId == studentId
            orderby parentProfile == null ? string.Empty : parentProfile.Name, assignment.Id
            select new ChildParentResponse(
                assignment.Id,
                parentProfile == null ? null : parentProfile.Name,
                parentProfile == null ? null : parentProfile.PhoneNumber,
                parentProfile == null ? null : parentProfile.Email))
        .ToListAsync(cancellationToken);

        var contacts = await db.StudentContacts
            .AsNoTracking()
            .Where(contact => contact.StudentId == studentId
                && (contact.Type == StudentContactType.Guardian || contact.Type == StudentContactType.Emergency))
            .OrderBy(contact => contact.Type)
            .ThenByDescending(contact => contact.IsPrimary)
            .ThenBy(contact => contact.Name)
            .Select(contact => new
            {
                contact.Id,
                contact.Type,
                contact.Name,
                contact.Relationship,
                contact.PhoneNumber,
                contact.Email,
                contact.IsPrimary
            })
            .ToListAsync(cancellationToken);

        var immunizations = await db.StudentImmunizations
            .AsNoTracking()
            .Where(immunization => immunization.StudentId == studentId)
            .OrderByDescending(immunization => immunization.AdministeredOn)
            .ThenBy(immunization => immunization.VaccineName)
            .Select(immunization => new ChildImmunizationResponse(
                immunization.Id,
                immunization.VaccineName,
                immunization.AdministeredOn,
                immunization.Dose,
                immunization.ProviderName,
                immunization.Notes))
            .ToListAsync(cancellationToken);

        var payments = await db.StudentPayments
            .AsNoTracking()
            .Where(payment => payment.StudentId == studentId)
            .OrderByDescending(payment => payment.PaidOn)
            .ThenBy(payment => payment.ReceiptNumber)
            .Select(payment => new
            {
                payment.Id,
                payment.PaidOn,
                payment.Description,
                payment.ReceiptNumber,
                payment.Amount,
                payment.CurrencyCode,
                payment.AcademicYear,
                payment.Status
            })
            .ToListAsync(cancellationToken);

        return new ParentChildProfileResponse(
            child.Id,
            child.Name,
            child.StudentNumber,
            child.SchoolName,
            child.SectionName,
            parents,
            contacts.Select(contact => new ChildContactResponse(
                contact.Id,
                contact.Type.ToString(),
                contact.Name,
                contact.Relationship,
                contact.PhoneNumber,
                contact.Email,
                contact.IsPrimary)).ToArray(),
            child.HealthProfile,
            immunizations,
            child.SchoolCard,
            payments.Select(payment => new ChildPaymentResponse(
                payment.Id,
                payment.PaidOn,
                payment.Description,
                payment.ReceiptNumber,
                payment.Amount,
                payment.CurrencyCode,
                payment.AcademicYear,
                payment.Status.ToString())).ToArray());
    }

    public async Task<string?> GetChildAvatarStorageKeyAsync(
        string identitySubject,
        Guid studentId,
        CancellationToken cancellationToken) =>
        await (
            from assignment in db.ParentStudentAssignments.AsNoTracking()
            join student in db.Students.AsNoTracking() on assignment.StudentId equals student.Id
            where assignment.IdentitySubject == identitySubject && student.Id == studentId
            select student.AvatarStorageKey)
        .SingleOrDefaultAsync(cancellationToken);

}
