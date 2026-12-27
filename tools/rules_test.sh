#!/bin/sh
# Builds and runs the rule tests. With a word it only runs the tests whose name holds it: tools/rules_test.sh Shots
cd "$(dirname "$0")/.." || exit 1
wrong=$(dotnet build -c Release -v q tests/Rules.Tests 2>&1 | grep -E " error " | sed 's/\[\/.*//' | sort -u)
[ -z "$wrong" ] || { echo "$wrong"; echo "Failed! It does not build."; exit 1; } # else the tests of the last build would run
dotnet test --no-build -c Release tests/Rules.Tests ${1:+--filter "FullyQualifiedName~$1"} 2>&1 | grep -vE "^\s*$|Stack Trace|Error Message|reflect|Reflection|^Test run|^A total|^Starting|Test Run" | head -${LINES_SHOWN:-60}
