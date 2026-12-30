using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MyHybridApp2.Application.Abstractions;
using MyHybridApp2.Contracts.Schools;
using MyHybridApp2.Domain.Schools;

namespace MyHybridApp2.Application.Schools;

public sealed class ParentProfileService(
    IAppDbContext db,
    IValidator<UpdateParentProfileRequest> validator) : IParentProfileService
{
    public async Task<ParentProfileResponse?> GetAsync(
        string identitySubject,
        CancellationToken cancellationToken) =>
        await db.ParentProfiles
            .AsNoTracking()
            .Where(profile => profile.IdentitySubject == identitySubject)
            .Select(profile => new ParentProfileResponse(profile.Name, profile.PhoneNumber, profile.Email))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<ParentProfileResponse> SyncNameAsync(
        string identitySubject,
        string identityName,
        CancellationToken cancellationToken)
    {
        var profile = await db.ParentProfiles
            .SingleOrDefaultAsync(item => item.IdentitySubject == identitySubject, cancellationToken);
        if (profile is null)
        {
            profile = ParentProfile.Create(identitySubject, identityName.Trim(), null, null);
            db.ParentProfiles.Add(profile);
            await db.SaveChangesAsync(cancellationToken);
        }
        else if (!string.Equals(profile.Name, identityName.Trim(), StringComparison.Ordinal))
        {
            profile.UpdateName(identityName.Trim());
            await db.SaveChangesAsync(cancellationToken);
        }

        return new ParentProfileResponse(profile.Name, profile.PhoneNumber, profile.Email);
    }

    public async Task<ParentProfileResponse> UpdateContactDetailsAsync(
        string identitySubject,
        string identityName,
        UpdateParentProfileRequest request,
        CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var profile = await db.ParentProfiles
            .SingleOrDefaultAsync(item => item.IdentitySubject == identitySubject, cancellationToken);
        if (profile is null)
        {
            profile = ParentProfile.Create(
                identitySubject,
                identityName.Trim(),
                Normalize(request.PhoneNumber),
                Normalize(request.Email));
            db.ParentProfiles.Add(profile);
        }
        else
        {
            profile.UpdateName(identityName.Trim());
            profile.UpdateContactDetails(Normalize(request.PhoneNumber), Normalize(request.Email));
        }

        await db.SaveChangesAsync(cancellationToken);
        return new ParentProfileResponse(profile.Name, profile.PhoneNumber, profile.Email);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class UpdateParentProfileRequestValidator : AbstractValidator<UpdateParentProfileRequest>
{
    public UpdateParentProfileRequestValidator()
    {
        RuleFor(request => request.PhoneNumber)
            .MaximumLength(ParentProfile.PhoneNumberMaxLength);
        RuleFor(request => request.Email)
            .MaximumLength(ParentProfile.EmailMaxLength)
            .EmailAddress()
            .When(request => !string.IsNullOrWhiteSpace(request.Email));
    }
}
