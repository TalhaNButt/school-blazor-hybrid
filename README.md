# .NET MAUI Blazor Hybrid Development Setup Guide

A comprehensive guide for setting up and running .NET MAUI Blazor Hybrid applications on macOS with Apple Silicon (M1/M2/M3).

## Table of Contents

- [Solution Architecture](#solution-architecture)
- [Prerequisites & Environment Setup](#prerequisites--environment-setup)
- [Clean Build Commands](#clean-build-commands)
- [Build and Run Commands](#build-and-run-commands)
- [Platform Comparison](#platform-comparison)
- [Common Issues & Fixes](#common-issues--fixes)
- [Quick Cheatsheet](#quick-cheatsheet)
- [Daily Workflow](#daily-workflow)

---

## Solution Architecture

The API follows **Clean Architecture**. The client is a thin MAUI host around a reusable Razor Class Library.

```
MyHybridApp2.slnx
global.json · Directory.Build.props · Directory.Packages.props · .editorconfig
src/
  Server/
    MyHybridApp2.Domain           entities and business rules (no dependencies)
    MyHybridApp2.Application      use cases (handlers), validators, IAppDbContext abstraction
    MyHybridApp2.Infrastructure   EF Core + PostgreSQL, entity configurations, migrations
    MyHybridApp2.Api              minimal API endpoints, ProblemDetails, OpenAPI, composition root
  Shared/
    MyHybridApp2.Shared           API contracts (request/response DTOs) used by the API and the clients
  Client/
    MyHybridApp2.UI               Razor Class Library: pages, layout, typed HttpClient services
    MyHybridApp2                  .NET MAUI host: platforms, resources, DI wiring
tests/
  MyHybridApp2.Application.Tests     unit tests (EF Core InMemory)
  MyHybridApp2.Api.IntegrationTests  end-to-end API tests against PostgreSQL in Docker (Testcontainers)
```

**Dependency rule:** `Api → Infrastructure → Application → Domain`. `Application` and `UI` both depend on `Shared`, and the client never references server projects.

**Conventions**
- Every NuGet version lives in `Directory.Packages.props`. Project files list packages without versions.
- Add a feature as `Application/<Feature>/<UseCase>.cs` (handler + validator), map it in `Api/Endpoints/<Feature>Endpoints.cs`, and register the handler in `Application/DependencyInjection.cs`.
- Validation errors return `400` ValidationProblem, `NotFoundException` returns `404`, and everything else returns `500` ProblemDetails (see `GlobalExceptionHandler`).
- Multi-school support: when it's needed, add `SchoolId` to `Domain/Common/Entity.cs` plus an EF global query filter in `AppDbContext`.

### Quick start: whole backend in one command (Podman or Docker)

`compose.yaml` starts PostgreSQL, Keycloak, applies EF Core migrations (a one-shot `migrations` container), then starts the API.
The image is built from `src/Server/MyHybridApp2.Api/Containerfile`.

```bash
podman compose up --build -d      # or: docker compose up --build -d
```

| URL | What |
|---|---|
| http://localhost:5206/scalar | API docs / try requests |
| http://localhost:5206/health | `Healthy` when the API can reach the database |
| `localhost:5432` | PostgreSQL (`localuser` / `local_password`, database `school_database`) |
| http://localhost:5207 | Keycloak (`admin` / `local_keycloak_admin`, realm `school-connect`) |

Then run the MAUI app (F5, or `dotnet build src/Client/MyHybridApp2 -t:Run -f net10.0-windows10.0.19041.0`). It is a native app, so it runs outside containers.

```bash
podman compose logs -f api        # follow API logs
podman compose up --build -d api  # rebuild and restart only the API after code changes
podman compose down               # stop everything (data is kept in the pgdata volume)
podman compose down -v            # stop and delete the database
```

To change credentials or ports, copy `.env.example` to `.env` and edit it.

### Keycloak authentication and authorization

The MAUI client is a public OIDC client and uses the system browser with Authorization Code + PKCE. It stores tokens in platform secure storage and sends the access token as a bearer token. The API validates token signatures, issuer and the `school-connect-api` audience. The client never collects or sends passwords to the API.

The mobile client's sign-in and post-logout callback is `myhybridapp2://callback`. Keycloak must allow that exact value in the `school-connect-mobile` client's **Valid post logout redirect URIs**. Realm JSON imports do not overwrite an already-created realm, so update this setting in the Keycloak Admin Console for existing installations.

On the first local startup, Keycloak imports `deploy/keycloak/realm-school-connect.json`, creating:

- Realm: `school-connect`
- Public MAUI client: `school-connect-mobile`
- API audience client: `school-connect-api`
- Realm roles: `admin`, `teacher`, `student`, `parent`
- Access-token mappers for roles, API audience, and the `school_id` user attribute

To give your existing Keycloak user the teacher role, open the Keycloak Admin Console (`http://localhost:5207` locally), choose the `school-connect` realm, then **Users** → select your user → **Role mapping** → **Assign role**. Filter to **Realm roles**, select `teacher`, and assign it. The role already exists in the imported realm, and its access-token mapper emits it as the API's `roles` claim. Sign out and back in so the next access token contains the updated role. The API teacher-profile endpoint additionally requires this role; the profile page is hidden from other roles.

Parent accounts should be assigned the `parent` realm role. Existing Keycloak realms are not overwritten on re-import, so add the role in the Admin Console if needed, assign it to parent accounts, then have them sign in again.

School and section choices are loaded from PostgreSQL after sign-in. The `schools` and `sections` tables contain the catalog; `user_school_assignments` and `user_section_assignments` map that catalog to a user's immutable Keycloak `sub`. The authenticated `GET /api/me/schools` and `GET /api/me/schools/{schoolCode}/sections` endpoints return only the caller's assignments. The `AddSchoolAndUserAssignments` migration also imports the existing demo school/section catalog, but intentionally creates no user assignments.

There is not yet an admin screen or API for managing these assignments. Until one is added, provision the school and section rows directly in the database, using the Keycloak user's `sub`, for example:

```sql
INSERT INTO user_school_assignments ("IdentitySubject", "SchoolId")
SELECT '<KEYCLOAK_USER_SUB>', school."Id"
FROM schools AS school
WHERE school."Code" = 'oakridge-school'
ON CONFLICT ("IdentitySubject", "SchoolId") DO NOTHING;

INSERT INTO user_section_assignments ("IdentitySubject", "SectionId")
SELECT '<KEYCLOAK_USER_SUB>', section."Id"
FROM sections AS section
JOIN schools AS school ON school."Id" = section."SchoolId"
WHERE school."Code" = 'oakridge-school'
  AND section."Code" = 'grade-10-a'
ON CONFLICT ("IdentitySubject", "SectionId") DO NOTHING;
```

The existing attendance/diary API still scopes requests using the Keycloak `school_id` attribute, so keep that attribute configured for those features. Selection is now assignment-database-backed; allowing a user to work with multiple schools throughout attendance/diary workflows will require updating those APIs and their authorization scope as a separate change. `teacher` and `admin` users can manage calendar events and section records; only those roles can read the roster's attendance and diary data. Posts and calendar data are not currently school-scoped in the data model.

Teacher school/section selection is restricted to the `teacher` role. Parents are routed to `/children-selection`, backed by `GET /api/me/children`, which requires the `parent` role and returns only children assigned to the caller's Keycloak `sub`. A student's current section is stored in `students.SectionId`, and a parent can be associated with children in different schools. The page shows child names only; choosing a child opens the existing generic home feed. A parent-child assignment workflow has not been added, so provision student and parent records directly until an admin workflow exists. For example, after applying the `AddStudentsAndParentAssignments` migration:

```sql
WITH student AS (
    INSERT INTO students ("SectionId", "Name", "StudentNumber")
    SELECT section."Id", 'Child Name', 'STUDENT-1001'
    FROM sections AS section
    JOIN schools AS school ON school."Id" = section."SchoolId"
    WHERE school."Code" = 'oakridge-school'
      AND section."Code" = 'grade-10-a'
    ON CONFLICT ("SectionId", "StudentNumber") DO UPDATE
        SET "Name" = EXCLUDED."Name"
    RETURNING "Id"
)
INSERT INTO parent_student_assignments ("IdentitySubject", "StudentId")
SELECT '<PARENT_KEYCLOAK_USER_SUB>', student."Id"
FROM student
ON CONFLICT ("IdentitySubject", "StudentId") DO NOTHING;
```

The signed-in sidebar reads the user's first and last name from Keycloak's `profile` claims (`given_name` and `family_name`). Profile photos are app-owned: the API stores them in the `user_profiles` table, keyed by the immutable Keycloak `sub` claim; it does not duplicate passwords or manage Keycloak accounts. Use **Change photo** in the sidebar to upload a PNG, JPEG, or WebP image up to 2 MB. The authenticated `GET` and `PUT /api/me/avatar` endpoints always resolve the profile from the caller's token, so clients cannot choose another user's profile.

Parent accounts can view a child's avatar from the child profile page. The authenticated `GET /api/me/children/{studentId}/avatar` endpoint verifies the parent-child assignment and serves the image from private local storage (`LocalApplicationData/MyHybridApp2/child-avatars` by default); images are not exposed as static files. Until admin staff can add child images, the client displays temporary Lego portrait placeholders from Random User when a saved avatar is unavailable. Parents cannot upload or change child images. Override the directory with `Storage:ChildAvatarDirectory`; replace the local file-storage provider before deploying to a shared or production environment.

Teacher details are stored separately in `teacher_profiles` and matched to the immutable Keycloak `sub`. The authenticated, read-only `GET /api/me/teacher-profile` endpoint requires the `teacher` realm role and returns only the caller's row; no profile-edit endpoint is exposed. To populate a teacher record, use the Keycloak user's ID (the `sub` claim) as `IdentitySubject` when inserting into `teacher_profiles`, for example:

```sql
INSERT INTO teacher_profiles
    ("IdentitySubject", "FirstName", "MiddleName", "LastName", "Gender", "BloodGroup",
     "DateOfBirth", "ContactNumber", "Email", "AcademicInstitute", "AcademicDegree", "Experience")
VALUES
    ('<KEYCLOAK_USER_ID>', 'First name', NULL, 'Last name', NULL, NULL,
     NULL, NULL, NULL, NULL, NULL, NULL)
ON CONFLICT ("IdentitySubject") DO UPDATE SET
    "FirstName" = EXCLUDED."FirstName",
    "MiddleName" = EXCLUDED."MiddleName",
    "LastName" = EXCLUDED."LastName",
    "Gender" = EXCLUDED."Gender",
    "BloodGroup" = EXCLUDED."BloodGroup",
    "DateOfBirth" = EXCLUDED."DateOfBirth",
    "ContactNumber" = EXCLUDED."ContactNumber",
    "Email" = EXCLUDED."Email",
    "AcademicInstitute" = EXCLUDED."AcademicInstitute",
    "AcademicDegree" = EXCLUDED."AcademicDegree",
    "Experience" = EXCLUDED."Experience";
```

Apply the `AddTeacherProfiles` EF migration with the normal compose startup or `dotnet ef database update`.

The Keycloak realm JSON and `start-dev` container settings are for local development only. Do not use the example admin/database passwords or HTTP configuration in production. Configure a public HTTPS Keycloak issuer and matching API `Identity` settings, and replace the release identity URL in `MauiProgram.cs`.

The development MAUI configuration uses `localhost:5207` on Apple platforms and `10.0.2.2:5207` on the Android emulator. For a physical device, configure a reachable HTTPS Keycloak hostname and add that exact issuer to the API's `Identity:ValidIssuers`. MAUI `WebAuthenticator` does not support Windows, so the Windows app signs in through the system browser with a loopback redirect (`http://127.0.0.1:7890/callback`, RFC 8252). Port 7890 must be free while signing in. If your `school-connect` realm was imported before this redirect URI was added, add `http://127.0.0.1:7890/callback` to **Clients → school-connect-mobile → Valid redirect URIs** and **Valid post logout redirect URIs** in the admin console, or re-import the realm.

The API integration-test host uses a test-only authentication scheme. It does not change or bypass the production bearer-token configuration.

> If you also run the API from VS Code/`dotnet run`, stop the `api` container first (`podman compose stop api`), because both use port 5206.

### Running from VS Code

Install the recommended extensions (C# Dev Kit, .NET MAUI). VS Code prompts for them from `.vscode/extensions.json`. Then choose a configuration in **Run and Debug** and press **F5**:

| Configuration | What starts | Use it when |
|---|---|---|
| **1. App + Backend (Podman)** | Podman: PostgreSQL + Keycloak + migrations + API (waits for `/health`), then the MAUI app under the debugger | Everyday app work |
| **2. API (debug) + DB (Podman)** | Podman: PostgreSQL + Keycloak + migrations. The API runs locally under the debugger and opens `/scalar` | Debugging API code |
| **3. Full debug: API + App** | Configuration 2 plus the MAUI app, debugging both | Tracing a request end to end |

Pick the app's target platform (Windows Machine, Mac Catalyst, Android emulator, ...) in the status bar before pressing F5.

**No debugger, one shortcut:** `Ctrl+Shift+B` (Windows) / `Cmd+Shift+B` (Mac) runs **Start everything**. It starts the Podman machine if needed, brings up the backend, waits for `/health`, then launches the app as a Windows desktop app or a Mac Catalyst app. It doesn't need the MAUI extension.

Everything works the same on Windows and macOS. Other tasks (Terminal → Run Task): `backend: down`, `backend: logs`, `test: all`.

### Running the API without containers

```bash
# Start the local database and Keycloak before running the API directly:
podman compose up -d postgres keycloak

# Connection string: appsettings.Development.json has a local default. Override it with user secrets:
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=school_database;Username=...;Password=..." --project src/Server/MyHybridApp2.Api

# Apply migrations
dotnet ef database update --project src/Server/MyHybridApp2.Infrastructure --startup-project src/Server/MyHybridApp2.Api

# Add a migration
dotnet ef migrations add <Name> --project src/Server/MyHybridApp2.Infrastructure --startup-project src/Server/MyHybridApp2.Api --output-dir Persistence/Migrations

# Run (http://localhost:5206, API reference UI at /scalar, health at /health)
dotnet run --project src/Server/MyHybridApp2.Api --launch-profile http
```

In Debug builds the MAUI app calls `http://localhost:5206` (`http://10.0.2.2:5206` on the Android emulator), so start the API first.

### Tests

```bash
dotnet test                                                   # all tests (integration tests need Docker running)
dotnet test --project tests/MyHybridApp2.Application.Tests    # unit tests only
```

> Run all commands below from the repository root. MAUI commands must name the app project (`src/Client/MyHybridApp2`): a bare `dotnet build -f net10.0-maccatalyst` applies that framework to every project in the solution and fails with NETSDK1005.

---

## Prerequisites & Environment Setup

### Verify Your Environment

Before running build commands, verify your environment is correctly configured:

```bash
# Check .NET SDK version
dotnet --version                                    # Should show 10.0.xxx

# Check installed workloads
dotnet workload list                                # Should include: maui, android, ios, maccatalyst

# Check Xcode version (critical for iOS builds)
xcodebuild -version                                 # Should be 27.0 or matching .NET workload

# Check Java JDK version
java -version                                       # Should be 17.x (not 27 or other versions)

# Check JAVA_HOME path
echo $JAVA_HOME                                     # Should point to JDK 17 installation

# Check Android emulator is running (for Android deployments)
adb devices                                         # Should list: emulator-5554 device

# Check available iOS simulators
xcrun simctl list devices available                 # List all iOS simulators
```

### Required Components

| Component | Version | Notes |
|-----------|---------|-------|
| .NET SDK | 10.0.401+ | Use ARM64 build for Apple Silicon |
| .NET MAUI Workload | 10.0+ | Includes android, ios, maccatalyst |
| Xcode | 27.0 | Must match .NET workload requirements |
| JDK | 17.x | Microsoft Build of OpenJDK or Temurin 17 |
| Android SDK | API 36+ | Install via Android Studio or sdkmanager |

### Setting JAVA_HOME Correctly

For Homebrew-installed OpenJDK 17 on Apple Silicon:

```bash
# Set JAVA_HOME in ~/.zshrc
export JAVA_HOME="/opt/homebrew/opt/openjdk@17/libexec/openjdk.jdk/Contents/Home"
export PATH="$JAVA_HOME/bin:$PATH"

# Reload shell
source ~/.zshrc

# Verify
java -version
```

For other JDK installations:

```bash
# List all available Java installations
/usr/libexec/java_home -V

# Set to specific version
export JAVA_HOME=$(/usr/libexec/java_home -v 17)
```

### Installing Missing Android SDK Platform

If you get `XA5207: Could not find android.jar for API level 36`:

```bash
# Install via sdkmanager
$HOME/Library/Android/sdk/cmdline-tools/latest/bin/sdkmanager "platforms;android-36"

# Or via Android Studio:
# Android Studio → Tools → SDK Manager → SDK Platforms → Check Android SDK Platform 36 → Apply
```

### Installing Android Emulator (AVD)

If you get `No devices are available for this project`:

```bash
# Create an Android Virtual Device
$SDKMGR="emulator" "platform-tools" "system-images;android-36;google_apis;arm64-v8a"

# Create the AVD
$AVDMGR create avd -n Pixel_API36 -k "system-images;android-36;google_apis;arm64-v8a" -d pixel_7

# Boot the emulator
$ANDROID_HOME/emulator/emulator -avd Pixel_API36 &

# Verify it's detected
adb devices
```

> **Note:** Always use `arm64-v8a` system images on Apple Silicon Macs for proper emulation performance.

---

## Clean Build Commands

### Full Clean Build (Recommended When Encountering Weird Errors)

```bash
# Remove all build artifacts
rm -rf obj bin
rm -rf **/obj **/bin

# Restore NuGet packages
dotnet restore

# Build all targets
dotnet build src/Client/MyHybridApp2 -f net10.0-maccatalyst
dotnet build src/Client/MyHybridApp2 -f net10.0-ios
dotnet build src/Client/MyHybridApp2 -f net10.0-android
```

### Clean NuGet Cache (If Dependency Issues Occur)

```bash
# Clear local NuGet cache
dotnet nuget locals all --clear

# Reinstall all NuGet packages
dotnet restore
```

### Repair Workload State (For Severe Corruption)

```bash
# Reset all workload manifests
dotnet workload repair

# Reinstall workloads
dotnet workload install maui
```

### Update Workload Versions

```bash
# Update to latest workload versions
dotnet workload update

# Update a specific workload
dotnet workload update --from-rollback-file <manifest-file>
```

---

## Build and Run Commands

### macOS (Mac Catalyst) ⚡ Fastest

Runs a native macOS app. No emulator needed.

```bash
# Build only
dotnet build src/Client/MyHybridApp2 -f net10.0-maccatalyst

# Build and run
dotnet run --project src/Client/MyHybridApp2 -f net10.0-maccatalyst

# Or in one command
dotnet build src/Client/MyHybridApp2 -t:Run -f net10.0-maccatalyst
```

### iOS Simulator

Requires Xcode 27.0 and iOS Simulator to be running.

```bash
# Build only
dotnet build src/Client/MyHybridApp2 -f net10.0-ios

# Build and run (auto-selects available simulator)
dotnet run --project src/Client/MyHybridApp2 -f net10.0-ios

# Specify a particular simulator
dotnet build src/Client/MyHybridApp2 -t:Run -f net10.0-ios \
  -p:RuntimeIdentifier=iossimulator-arm64 \
  -p:_DeviceName="iPhone 15 Pro" \
  -p:_TargetIdiom=Simulator

# List available simulators first
xcrun simctl list devices available
```

### Android Emulator

Requires an Android emulator to be running (check with `adb devices`).

```bash
# Build only
dotnet build src/Client/MyHybridApp2 -f net10.0-android

# Build and run (deploys to first available emulator)
dotnet run --project src/Client/MyHybridApp2 -f net10.0-android

# Target specific emulator
dotnet build src/Client/MyHybridApp2 -t:Run -f net10.0-android \
  -p:AdbTarget=-s\ emulator-5554
```

---

## Platform Comparison

| Platform | Build Time | Runtime | Emulator Required | Notes |
|----------|------------|---------|-------------------|-------|
| **macOS** | ~15-30s | Native | ❌ No | Fastest development loop |
| **iOS** | ~20-40s | Simulator | ✅ Yes | Need Xcode 27.0 + Simulator |
| **Android** | ~30-50s | Emulator | ✅ Yes | Need AVD (arm64-v8a images) |

### Build Performance Tips

```bash
# Use Release mode for faster builds (no debugger symbols)
dotnet build src/Client/MyHybridApp2 -c Release -f net10.0-maccatalyst

# Parallel build for multiple targets
dotnet build src/Client/MyHybridApp2 -f net10.0-maccatalyst &
dotnet build src/Client/MyHybridApp2 -f net10.0-ios &
dotnet build src/Client/MyHybridApp2 -f net10.0-android
wait

# Skip specific target if not needed
dotnet build src/Client/MyHybridApp2 -f net10.0-maccatalyst -p:BuildAndroid=false
```

---

## Common Issues & Fixes

### Xcode Version Mismatch

**Error:** `This version of .NET for iOS (27.0.10722) requires Xcode 27.0. The current version of Xcode is 27.2.`

**Solution:**
```bash
# Install Xcode 27.0 alongside 27.2
# 1. Download from Apple Developer site
# 2. Rename before opening: mv Xcode.app Xcode_27.0.app
# 3. Move to Applications
# 4. Switch to it
sudo xcode-select --switch /Applications/Xcode_27.0.app

# Verify
xcodebuild -version
```

### Java SDK Validation Error

**Error:** `Failed to get the Java SDK version because the returned value does not appear to contain a valid version number.`

**Solution:**
```bash
# Ensure JDK 17 is installed and JAVA_HOME is set correctly
export JAVA_HOME="/opt/homebrew/opt/openjdk@17/libexec/openjdk.openjdk.jdk/Contents/Home"

# Or pin in project file
# In .csproj:
# <JavaSdkDirectory>/path/to/jdk17</JavaSdkDirectory>
```

### Missing Android Platform SDK

**Error:** `XA5207: Could not find android.jar for API level 36`

**Solution:**
```bash
# Install the missing SDK platform
sdkmanager "platforms;android-36"

# Or via dotnet target
dotnet build src/Client/MyHybridApp2 -t:InstallAndroidDependencies -f net10.0-android \
  -p:AndroidSdkDirectory=$HOME/Library/Android/sdk
```

### No Devices Found for Android

**Error:** `No devices are available for this project`

**Solution:**
```bash
# Start Android emulator first
open -a "Android Studio"

# Then verify with adb
adb devices

# Should show: emulator-5554 device
```

### Workspace Permission Errors

**Error:** `Operation not permitted` when renaming/moving files

**Solution:**
```bash
# Remove quarantine attribute
xattr -rd com.apple.quarantine /path/to/file

# Or move from Downloads folder before final location
```

---

## Quick Cheatsheet

| Goal | Command |
|------|---------|
| **Quick test** | `dotnet run --project src/Client/MyHybridApp2 -f net10.0-maccatalyst` |
| **iOS test** | `dotnet run --project src/Client/MyHybridApp2 -f net10.0-ios` |
| **Android test** | `dotnet run --project src/Client/MyHybridApp2 -f net10.0-android` |
| **Full rebuild** | `rm -rf obj bin; dotnet restore; dotnet build` |
| **Check emulators** | `adb devices` & `xcrun simctl list devices` |
| **Check workloads** | `dotnet workload list` |
| **Check Xcode** | `xcodebuild -version` |
| **Clear NuGet cache** | `dotnet nuget locals all --clear` |
| **Repair workloads** | `dotnet workload repair` |

---

## Daily Workflow

```bash
# 1. Start with macOS for fastest feedback loop
dotnet run --project src/Client/MyHybridApp2 -f net10.0-maccatalyst

# 2. Test on iOS when making platform-specific changes
dotnet run --project src/Client/MyHybridApp2 -f net10.0-ios

# 3. Final validation on Android
dotnet run --project src/Client/MyHybridApp2 -f net10.0-android

# 4. Clean only if you hit weird caching issues
dotnet clean && dotnet build
```

### Complete Bash Script

Save this as `run-all-platforms.sh`:

```bash
#!/bin/bash
# run-all-platforms.sh - Build and run on all platforms

echo "=== Cleaning All Builds ==="
rm -rf obj bin **/obj **/bin
dotnet restore

echo "=== Building All Targets ==="
dotnet build src/Client/MyHybridApp2 -f net10.0-maccatalyst
dotnet build src/Client/MyHybridApp2 -f net10.0-ios
dotnet build src/Client/MyHybridApp2 -f net10.0-android

echo "=== Running macOS ==="
dotnet run --project src/Client/MyHybridApp2 -f net10.0-maccatalyst &

echo "=== Waiting 10 seconds for macOS launch ==="
sleep 10

echo "=== Run iOS (ensure Simulator is open) ==="
dotnet run --project src/Client/MyHybridApp2 -f net10.0-ios &

echo "=== Run Android (ensure emulator is running) ==="
dotnet run --project src/Client/MyHybridApp2 -f net10.0-android
```

Execute with:

```bash
chmod +x run-all-platforms.sh
./run-all-platforms.sh
```

---

## Additional Resources

- [.NET MAUI Documentation](https://learn.microsoft.com/en-us/dotnet/maui/)
- [Xcode Requirement Troubleshooting](https://learn.microsoft.com/en-us/dotnet/ios/troubleshooting/xcode-requirement)
- [Android Error XA5207](https://learn.microsoft.com/en-us/dotnet/android/messages/xa5207)
- [Blazor Hybrid Guide](https://learn.microsoft.com/en-us/aspnet/core/blazor/hybrid/)
- [.NET for Android Messages](https://learn.microsoft.com/en-us/dotnet/android/messages/)

---

*Generated for .NET MAUI Blazor Hybrid development on macOS (Apple Silicon)*