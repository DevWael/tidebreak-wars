#!/bin/sh
# Builds and runs the rule tests. With a word it only runs the tests whose name holds it: tools/rules_test.sh Shots
cd "$(dirname "$0")/.." || exit 1
wrong=$(dotnet build -c Release -v q tests/Rules.Tests 2>&1 | grep -E " error " | sed 's/\[\/.*//' | sort -u)
[ -z "$wrong" ] || { echo "$wrong"; echo "Failed! It does not build."; exit 1; } # else the tests of the last build would run
export DOTNET_GCgen0size=0x4000000 DOTNET_GCConserveMemory=7 # the collector tidies up after 64 MB and not after 256: a tenth faster, and less memory
told=$(mktemp); trap 'rm -f "$told"' EXIT
dotnet test --no-build -c Release tests/Rules.Tests ${1:+--filter "FullyQualifiedName~$1"} > "$told" 2>&1; result=$?
grep -vE "^\s*$|Stack Trace|Error Message|reflect|Reflection|^Test run|^A total|^Starting|Test Run" "$told" | head -${LINES_SHOWN:-60}
grep -q "run was aborted" "$told" && { echo "Failed! The run stopped before its end: not all tests ran (often too little memory)."; exit 1; } # it says Passed! for those that did run
exit $result
