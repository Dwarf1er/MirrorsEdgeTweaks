#!/usr/bin/env bash
# Fork: merges upstream's main branch, then lists the upstream changes that need porting by hand, builds and tests. See FORK.md.
#
#   tools/upstream-sync.sh                  fetch and merge upstream/main
#   tools/upstream-sync.sh --report [rev]   list what to port for a merge commit (default HEAD), such as after resolving conflicts
set -euo pipefail

cd "$(git rev-parse --show-toplevel)"

UPSTREAM_URL="https://github.com/softsoundd/MirrorsEdgeTweaks.git"

# Upstream files that the fork keeps but does not compile, read from the projects' Compile Remove lists, plus WPF XAML.
not_compiled() {
    local project
    for project in MirrorsEdgeTweaks MirrorsEdgeTweaks.Tests; do
        sed -n 's/.*<Compile Remove="\([^"]*\)".*/\1/p' "$project/Directory.Build.targets" | tr '\\' '/' | sed "s|^|$project/|"
    done
}

report() {
    local merge=$1
    if ! git rev-parse --verify --quiet "$merge^2" >/dev/null; then
        echo "$merge is not a merge commit." >&2
        exit 1
    fi

    local base tip
    base=$(git merge-base "$merge^1" "$merge^2")
    tip=$(git rev-parse "$merge^2")

    local skipped
    skipped=$(not_compiled)

    local file to_port=()
    while IFS= read -r file; do
        [[ -z $file ]] && continue
        if [[ $file == *.xaml ]] || grep -qxF "$file" <<<"$skipped"; then
            to_port+=("$file  (not compiled: port to its Avalonia counterpart)")
        elif [[ $(git check-attr merge -- "$file" | sed 's/.*: //') == ours ]]; then
            to_port+=("$file  (the fork keeps its own version: port what applies)")
        fi
    done < <(git diff --name-only "$base" "$tip")

    echo
    if ((${#to_port[@]} == 0)); then
        echo "Nothing to port by hand: every upstream change merged into compiled code."
    else
        echo "Upstream changes to port by hand (see the table in FORK.md):"
        printf '  %s\n' "${to_port[@]}"
        echo
        echo "Show one with: git diff ${base:0:10} ${tip:0:10} -- <file>"
    fi
}

if [[ ${1:-} == --report ]]; then
    report "${2:-HEAD}"
    exit 0
fi

git remote get-url upstream >/dev/null 2>&1 || git remote add upstream "$UPSTREAM_URL"
git config rerere.enabled true
git config rerere.autoupdate true
git config merge.ours.driver true

if [[ -n $(git status --porcelain) ]]; then
    echo "Commit or stash your changes before merging upstream." >&2
    exit 1
fi

git fetch upstream
if git merge-base --is-ancestor upstream/main HEAD; then
    echo "Already up to date with upstream/main."
    exit 0
fi

version=$(git show upstream/main:MirrorsEdgeTweaks/MirrorsEdgeTweaks.csproj | sed -n 's|.*<Version>\(.*\)</Version>.*|\1|p')
if ! git merge --no-ff --no-edit -m "chore: merge upstream ${version:-main}" upstream/main; then
    echo
    echo "Resolve the conflicts, commit the merge, then run: tools/upstream-sync.sh --report" >&2
    exit 1
fi

report HEAD

echo
echo "Building with warnings as errors, then testing."
dotnet build MirrorsEdgeTweaks.slnx --configuration Release -warnaserror
dotnet test --solution MirrorsEdgeTweaks.slnx --configuration Release --no-build
