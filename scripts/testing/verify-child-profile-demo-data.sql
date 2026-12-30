-- DEMO ONLY: verify child profile seed coverage without displaying personal identifiers.
-- A parent assignment can lack a profile until that parent next authenticates; the API syncs it then.
DO $$
BEGIN
    IF current_database() <> 'school_database' THEN
        RAISE EXCEPTION 'Demo verification is restricted to the local school_database database.';
    END IF;
END
$$;

SELECT 'students' AS check_name, count(*) AS row_count
FROM students
UNION ALL
SELECT 'parent assignments without a parent profile', count(*)
FROM parent_student_assignments AS assignment
LEFT JOIN parent_profiles AS profile
    ON profile."IdentitySubject" = assignment."IdentitySubject"
WHERE profile."Id" IS NULL
UNION ALL
SELECT 'leftover synthetic parent profiles', count(*)
FROM parent_profiles
WHERE "Name" LIKE 'Demo Parent %'
  AND "Email" LIKE 'demo.parent.%@example.test'
UNION ALL
SELECT 'demo guardian and emergency contacts', count(*)
FROM student_contacts
WHERE "Name" IN ('Demo Guardian', 'Demo Emergency Contact')
UNION ALL
SELECT 'demo health profiles', count(*)
FROM student_health_profiles
WHERE "Notes" LIKE 'DEMO DATA ONLY%'
UNION ALL
SELECT 'demo immunizations', count(*)
FROM student_immunizations
WHERE "VaccineName" = 'DEMO ONLY - not a vaccine'
UNION ALL
SELECT 'demo school cards', count(*)
FROM student_school_cards
WHERE "CardNumber" LIKE 'DEMO-%'
UNION ALL
SELECT 'demo payments', count(*)
FROM student_payments
WHERE "Description" LIKE 'DEMO DATA ONLY%';
