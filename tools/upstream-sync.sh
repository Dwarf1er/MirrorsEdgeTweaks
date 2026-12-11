#!/usr/bin/env bash
# Fork: merges upstream's main branch, then lists the upstream changes that need porting by hand, builds and tests. See FORK.md.
#
#   tools/upstream-sync.sh                  fetch and merge upstream/main
#   tools/upstream-sync.sh --report [rev]   list what to port for a merge commit (default HEAD), such as after resolving conflicts
#   tools/upstream-sync.sh --check          fetch, then describe in Markdown what merging upstream/main would bring, without merging.
#                                           Prints nothing when HEAD already has every upstream commit. The Upstream watch workflow uses it.
set -euo pipefail

cd "$(git rev-parse --show-toplevel)"

UPSTREAM_URL="https://github.com/softsoundd/MirrorsEdgeTweaks.git"
UPSTREAM_WEB="https://github.com/softsoundd/MirrorsEdgeTweaks"
# GitHub Actions sets these, so the issue links to the repository that the workflow runs in.
FORK_WEB="${GITHUB_SERVER_URL:-https://github.com}/${GITHUB_REPOSITORY:-Dwarf1er/MirrorsEdgeTweaks-CrossPlatform}"

# Upstream files that the fork keeps but does not compile, read from the projects' Compile Remove lists, plus WPF XAML.
not_compiled() {
    local project
    for project in MirrorsEdgeTweaks MirrorsEdgeTweaks.Tests; do
        sed -n 's/.*<Compile Remove="\([^"]*\)".*/\1/p' "$project/Directory.Build.targets" | tr '\\' '/' | sed "s|^|$project/|"
    done
}

# Prints "<file>\t<reason>" for each upstream change between base and tip that a merge cannot bring into compiled code.
changes_to_port() {
    local base=$1 tip=$2 skipped file
    skipped=$(not_compiled)
    while IFS= read -r file; do
        [[ -z $file ]] && continue
        if [[ $file == *.xaml ]] || grep -qxF "$file" <<<"$skipped"; then
            printf '%s\t%s\n' "$file" "not compiled: port to its Avalonia counterpart"
        elif [[ $(git check-attr merge -- "$file" | sed 's/.*: //') == ours ]]; then
            printf '%s\t%s\n' "$file" "the fork keeps its own version: port what applies"
        fi
    done < <(git diff --name-only "$base" "$tip")
}

upstream_version() {
    git show "$1:MirrorsEdgeTweaks/MirrorsEdgeTweaks.csproj" | sed -n 's|.*<Version>\(.*\)</Version>.*|\1|p'
}

setup() {
    git remote get-url upstream >/dev/null 2>&1 || git remote add upstream "$UPSTREAM_URL"
    git config rerere.enabled true
    git config rerere.autoupdate true
    git config merge.ours.driver true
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

    local to_port
    to_port=$(changes_to_port "$base" "$tip")

    echo
    if [[ -z $to_port ]]; then
        echo "Nothing to port by hand: every upstream change merged into compiled code."
    else
        echo "Upstream changes to port by hand (see the table in FORK.md):"
        awk -F'\t' '{ printf "  %s  (%s)\n", $1, $2 }' <<<"$to_port"
        echo
        echo "Show one with: git diff ${base:0:10} ${tip:0:10} -- <file>"
    fi
}

check() {
    setup
    git fetch --quiet upstream
    if git merge-base --is-ancestor upstream/main HEAD; then
        return
    fi

    local base tip version count conflicts to_port
    base=$(git merge-base HEAD upstream/main)
    tip=$(git rev-parse upstream/main)
    version=$(upstream_version "$tip")
    count=$(git rev-list --count --no-merges "HEAD..$tip")

    # merge-tree merges in memory, with the same attributes and merge drivers as a real merge, and lists the conflicted files.
    conflicts=""
    if ! output=$(git merge-tree --write-tree --name-only --no-messages HEAD "$tip"); then
        conflicts=$(tail -n +2 <<<"$output")
    fi
    to_port=$(changes_to_port "$base" "$tip")

    echo "Upstream has $count new commit(s), up to version ${version:-unknown}."
    echo
    echo "### Merge"
    echo
    if [[ -z $conflicts ]]; then
        echo "Merges without conflicts."
    else
        echo "Conflicts in:"
        echo
        sed 's/.*/- `&`/' <<<"$conflicts"
    fi
    echo
    echo 'Run `mise run upstream` (or `tools/upstream-sync.sh`) to merge, build and test.'
    echo
    echo "### To port by hand"
    echo
    if [[ -z $to_port ]]; then
        echo "Nothing: every upstream change merges into compiled code."
    else
        awk -F'\t' '{ printf "- `%s` (%s)\n", $1, $2 }' <<<"$to_port"
        echo
        echo "See the table in [FORK.md]($FORK_WEB/blob/main/FORK.md). Compare: [\`${base:0:10}...${tip:0:10}\`]($UPSTREAM_WEB/compare/$base...$tip)"
    fi
    echo
    echo "### Commits"
    echo
    git log --no-merges --format="- [\`%h\`]($UPSTREAM_WEB/commit/%H) %s" "HEAD..$tip" | head -n 50
    if ((count > 50)); then
        echo "- ...and $((count - 50)) more"
    fi
}

case ${1:-} in
    --report)
        report "${2:-HEAD}"
        exit 0
        ;;
    --check)
        check
        exit 0
        ;;
    "")
        ;;
    *)
        echo "Unknown option: $1 (use --report or --check, or no option to merge)" >&2
        exit 2
        ;;
esac

setup

if [[ -n $(git status --porcelain) ]]; then
    echo "Commit or stash your changes before merging upstream." >&2
    exit 1
fi

git fetch upstream
if git merge-base --is-ancestor upstream/main HEAD; then
    echo "Already up to date with upstream/main."
    exit 0
fi

version=$(upstream_version upstream/main)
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
