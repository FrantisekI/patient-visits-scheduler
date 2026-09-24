.PHONY: all build run test coverage open-coverage clean avalonia publish publish-windows publish-linux

FRONTEND_PROJECT := src/AvaloniaFrontend/AvaloniaFrontend.csproj
PUBLISH_DIR := artifacts
PUBLISH_OPTIONS := --self-contained true -p:PublishSingleFile=false -p:PublishTrimmed=false -p:DebugType=None -p:DebugSymbols=false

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
run-backend:
	dotnet run --project src/PatientVisitsScheduler/PatientVisitsScheduler.csproj -- $(ARGS)

run-frontend:
	dotnet run --project src/AvaloniaFrontend/AvaloniaFrontend.csproj -- $(ARGS)

run: run-frontend

# Build the solution
build:
	dotnet build src/src.sln

# Create self-contained release directories. They include the .NET runtime and
# native dependencies such as the OR-Tools libraries; distribute each directory
# as a whole (or archive it) rather than copying only the executable.
publish: publish-windows publish-linux

publish-windows:
	dotnet publish $(FRONTEND_PROJECT) -c Release -r win-x64 $(PUBLISH_OPTIONS) -o $(PUBLISH_DIR)/PatientVisitsScheduler-win-x64

publish-linux:
	dotnet publish $(FRONTEND_PROJECT) -c Release -r linux-x64 $(PUBLISH_OPTIONS) -o $(PUBLISH_DIR)/PatientVisitsScheduler-linux-x64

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
