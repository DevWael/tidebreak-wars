#!/bin/sh
# Builds and runs the rule tests. With a word it only runs the tests whose name holds it: tools/rules_test.sh Shots
cd "$(dirname "$0")/.." || exit 1
dotnet build -c Release -v q tests/Rules.Tests 2>&1 | grep -E " error |rror\(s\)" | sed 's/\[\/.*//' | sort -u
dotnet test --no-build -c Release tests/Rules.Tests ${1:+--filter "FullyQualifiedName~$1"} 2>&1 | grep -vE "^\s*$|Stack Trace|Error Message|reflect|Reflection|^Test run|^A total|^Starting|Test Run" | head -${LINES_SHOWN:-60}
