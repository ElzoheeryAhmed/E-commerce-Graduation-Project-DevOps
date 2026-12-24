# Unit tests for GraduationProject

## Before you start
- The uploaded archive has no `Data/` folder, so `AppDbContext` is missing. Restore it, or the app will not compile.
- The tests assume `AppDbContext` has a constructor taking `DbContextOptions<AppDbContext>`.
- These tests have **not been compiled or run** yet.
- You need the .NET 6 SDK and access to nuget.org. No database or AWS account is needed.

## Run
Put `GraduationProject.Tests/` next to `GraduationProject/` (not inside it), then from the parent folder:

    dotnet --version                      # expect 6.x (or newer SDK plus the .NET 6 runtime)
    dotnet test GraduationProject.Tests

Tests tagged `KnownBug` describe correct behaviour that the code does not have yet, so they should fail.

    dotnet test GraduationProject.Tests --filter "Category!=KnownBug"   # should pass
    dotnet test GraduationProject.Tests --filter "Category=KnownBug"    # bug list

## Coverage

    rm -rf coverage coverage-report
    dotnet test GraduationProject.Tests --collect:"XPlat Code Coverage" --results-directory ./coverage
    dotnet tool install -g dotnet-reportgenerator-globaltool --version 5.1.26
    reportgenerator -reports:"coverage/**/coverage.cobertura.xml" -targetdir:coverage-report \
      -reporttypes:"Html;TextSummary" -classfilters:"-GraduationProject.Migrations.*"
    cat coverage-report/Summary.txt

Open `coverage-report/index.html` for line-by-line results. If `reportgenerator` is not found, add `~/.dotnet/tools` to PATH.

## Not covered yet
Product, Review, Brand, ProductCategory, Issue, User and DbSeeder controller behaviour, the generic repository's queries, and `Program.cs` startup.
These unit tests use EF InMemory, which does not check SQL translation or constraints.
