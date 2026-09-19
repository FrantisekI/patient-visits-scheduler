.PHONY: all build run test coverage open-coverage clean avalonia

all: build

# Create an Avalonia UserControl under src/AvaloniaFrontend.
# Usage: make avalonia LOCATION=Views/Pages/ResultsView
avalonia:
ifndef LOCATION
	$(error Usage: make avalonia LOCATION=Views/Pages/ResultsView)
endif
	@case "$(LOCATION)" in \
		Views/*) ;; \
		*) echo "LOCATION must be relative to src/AvaloniaFrontend and start with Views/." >&2; exit 2 ;; \
	esac
	@control_path="$(LOCATION)"; \
	control_name="$${control_path##*/}"; \
	control_directory="$${control_path%/*}"; \
	namespace="AvaloniaFrontend.$$(printf '%s' "$$control_directory" | tr '/' '.')"; \
	dotnet new avalonia.usercontrol \
		-n "$$control_name" \
		--namespace "$$namespace" \
		-o "src/AvaloniaFrontend/$$control_directory"

# Run the console application
run:
	dotnet run --project src/PatientVisitsScheduler/PatientVisitsScheduler.csproj -- $(ARGS)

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
	rm -rf coveragereport tests/**/TestResults src/obj/ tests/obj
