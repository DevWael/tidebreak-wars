#!/bin/sh
# run.sh TREE OUT [minutes]: builds TREE's rules and prints fingerprints
. /opt/tidebreak/env.sh
o=/tmp/claude-0/s/937132378725/scratchpad/prints/out-$(basename $1)
cd /tmp/claude-0/s/937132378725/scratchpad/prints && rm -rf obj && dotnet build -c Release -v q -p:Tree=$1 -o $o Prints.csproj 2>&1 | grep -E "error|rror\(s\)" | sort -u
dotnet $o/Prints.dll ${3:-8} > $2 2> $2.log; tail -1 $2.log
