.PHONY: all build test coverage open-coverage clean

all: build

# Build the solution
build:
	dotnet build src/src.sln

# Run unit tests
test:
	dotnet test src/src.sln

# Run unit tests with code coverage and generate HTML_Dark report
coverage:
	dotnet test src/src.sln --collect:"XPlat Code Coverage"
	reportgenerator -reports:"tests/**/coverage.cobertura.xml" -targetdir:"coveragereport" -reporttypes:Html_Dark
	@echo "Coverage report generated in coveragereport/index.html"

# Generate coverage report and open it in the default browser
open-coverage: coverage
	xdg-open coveragereport/index.html

# Clean build artifacts, test results, and coverage reports
clean:
	dotnet clean src/src.sln
	rm -rf coveragereport tests/**/TestResults
