#!/usr/bin/env sh
# Runs the golden-file and bridge tests.
set -e
cd "$(dirname "$0")/.."
dotnet run --project tests/Valyrian.Tests
