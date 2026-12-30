-- DEMO ONLY: synthetic child profile data for local/testing databases.
-- Parent names come from Keycloak at sign-in; this script never invents parent identities.
-- Safe to re-run: updates only previously seeded demo records and preserves other data.
BEGIN;

DO $$
BEGIN
    IF current_database() <> 'school_database' THEN
        RAISE EXCEPTION 'Demo seed is restricted to the local school_database database.';
    END IF;
END
$$;

DELETE FROM parent_profiles
WHERE "Name" LIKE 'Demo Parent %'
  AND "Email" LIKE 'demo.parent.%@example.test';

INSERT INTO student_contacts
    ("Id", "StudentId", "Type", "Name", "Relationship", "PhoneNumber", "Email", "IsPrimary")
SELECT
    gen_random_uuid(),
    student."Id",
    'Guardian',
    'Demo Guardian',
    'Demo relationship',
    '+1-202-555-0141',
    'demo.guardian@example.test',
    false
FROM students AS student
WHERE NOT EXISTS (
    SELECT 1
    FROM student_contacts AS contact
    WHERE contact."StudentId" = student."Id"
      AND contact."Type" = 'Guardian'
      AND contact."Name" = 'Demo Guardian'
);

INSERT INTO student_contacts
    ("Id", "StudentId", "Type", "Name", "Relationship", "PhoneNumber", "Email", "IsPrimary")
SELECT
    gen_random_uuid(),
    student."Id",
    'Emergency',
    'Demo Emergency Contact',
    'Demo relationship',
    '+1-202-555-0142',
    'demo.emergency@example.test',
    false
FROM students AS student
WHERE NOT EXISTS (
    SELECT 1
    FROM student_contacts AS contact
    WHERE contact."StudentId" = student."Id"
      AND contact."Type" = 'Emergency'
      AND contact."Name" = 'Demo Emergency Contact'
);

INSERT INTO student_health_profiles
    ("Id", "StudentId", "BloodType", "Allergies", "MedicalConditions", "Medications",
     "PhysicianName", "PhysicianPhoneNumber", "Notes")
SELECT
    gen_random_uuid(),
    student."Id",
    'TEST',
    'DEMO DATA ONLY - not a real allergy record',
    'DEMO DATA ONLY - not a real medical condition',
    'DEMO DATA ONLY - not a real medication',
    'Demo Physician (not real)',
    '+1-202-555-0199',
    'DEMO DATA ONLY - not valid health information'
FROM students AS student
ON CONFLICT ("StudentId") DO UPDATE
SET "BloodType" = EXCLUDED."BloodType",
    "Allergies" = EXCLUDED."Allergies",
    "MedicalConditions" = EXCLUDED."MedicalConditions",
    "Medications" = EXCLUDED."Medications",
    "PhysicianName" = EXCLUDED."PhysicianName",
    "PhysicianPhoneNumber" = EXCLUDED."PhysicianPhoneNumber",
    "Notes" = EXCLUDED."Notes"
WHERE student_health_profiles."Notes" LIKE 'DEMO DATA ONLY%';

INSERT INTO student_immunizations
    ("Id", "StudentId", "VaccineName", "AdministeredOn", "Dose", "ProviderName", "Notes")
SELECT
    gen_random_uuid(),
    student."Id",
    'DEMO ONLY - not a vaccine',
    DATE '2026-01-15',
    'Test record',
    'Demo provider (not real)',
    'DEMO DATA ONLY - not a medical record'
FROM students AS student
WHERE NOT EXISTS (
    SELECT 1
    FROM student_immunizations AS immunization
    WHERE immunization."StudentId" = student."Id"
      AND immunization."VaccineName" = 'DEMO ONLY - not a vaccine'
);

INSERT INTO student_school_cards
    ("Id", "StudentId", "IsIssued", "CardNumber", "IssuedOn", "ExpiresOn", "DocumentStorageKey")
SELECT
    gen_random_uuid(),
    student."Id",
    true,
    'DEMO-' || left(replace(student."Id"::text, '-', ''), 16),
    DATE '2026-01-15',
    DATE '2027-01-15',
    NULL
FROM students AS student
ON CONFLICT ("StudentId") DO UPDATE
SET "IsIssued" = EXCLUDED."IsIssued",
    "CardNumber" = EXCLUDED."CardNumber",
    "IssuedOn" = EXCLUDED."IssuedOn",
    "ExpiresOn" = EXCLUDED."ExpiresOn",
    "DocumentStorageKey" = EXCLUDED."DocumentStorageKey"
WHERE student_school_cards."CardNumber" LIKE 'DEMO-%';

INSERT INTO student_payments
    ("Id", "StudentId", "PaidOn", "Description", "ReceiptNumber", "Amount",
     "CurrencyCode", "AcademicYear", "Status")
SELECT
    gen_random_uuid(),
    student."Id",
    demo_payment.paid_on,
    'DEMO DATA ONLY - ' || lower(demo_payment.receipt_suffix) || ' fee',
    'DEMO-' || left(replace(student."Id"::text, '-', ''), 16) || '-' || demo_payment.receipt_suffix,
    demo_payment.amount,
    'PKR',
    '2026-2027',
    demo_payment.status
FROM students AS student
CROSS JOIN (
    VALUES
        ('TUITION', DATE '2026-08-17', 18500.00::numeric, 'Paid'),
        ('BOOKS', DATE '2026-09-05', 2500.00::numeric, 'Pending')
) AS demo_payment(receipt_suffix, paid_on, amount, status)
ON CONFLICT ("StudentId", "ReceiptNumber") DO UPDATE
SET "PaidOn" = EXCLUDED."PaidOn",
    "Description" = EXCLUDED."Description",
    "Amount" = EXCLUDED."Amount",
    "CurrencyCode" = EXCLUDED."CurrencyCode",
    "AcademicYear" = EXCLUDED."AcademicYear",
    "Status" = EXCLUDED."Status"
WHERE student_payments."Description" LIKE 'DEMO DATA ONLY%';

SELECT 'parent_profiles' AS table_name, count(*) AS demo_rows
FROM parent_profiles
WHERE "Name" LIKE 'Demo Parent %'
   OR "Email" LIKE 'demo.parent.%@example.test'
UNION ALL
SELECT 'student_contacts', count(*)
FROM student_contacts
WHERE "Name" IN ('Demo Guardian', 'Demo Emergency Contact')
UNION ALL
SELECT 'student_health_profiles', count(*)
FROM student_health_profiles
WHERE "Notes" LIKE 'DEMO DATA ONLY%'
UNION ALL
SELECT 'student_immunizations', count(*)
FROM student_immunizations
WHERE "VaccineName" = 'DEMO ONLY - not a vaccine'
UNION ALL
SELECT 'student_school_cards', count(*)
FROM student_school_cards
WHERE "CardNumber" LIKE 'DEMO-%'
UNION ALL
SELECT 'student_payments', count(*)
FROM student_payments
WHERE "Description" LIKE 'DEMO DATA ONLY%';

COMMIT;
