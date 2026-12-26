# Content Build and Release

| Field | Value |
|---|---|
| Version | 1.2.2 |
| Status | Living |
| Date | 2026-12-26 |

This specification owns the content build and release lifecycle contract.
For setup, public APIs and examples, use the
[Content Pipeline guide](../../Documentations/docs/core_content_pipeline.md).

## Responsibility and Flow

Content Pipeline is an Editor-only boundary between a project's source model
and Unity's content build machinery. The project owns source discovery,
generated metadata, inclusion policy, workflow UI, Player integration and
publication. Ceres owns dependency planning, build artifacts, release indexing
and the Editor content mount. It does not depend on a downstream product's
catalog conventions.

The flow is source discovery → temporary metadata → complete dependency graph
→ validation → baseline or update → release index → project-owned deployment.
The same graph supplies Editor AssetDatabase access. Generated sources remain
alive until every build or packaging step that refers to them has finished.

Persistent Addressable groups are not the source of truth. A build's temporary
Addressables model must not populate or replace the project's maintained groups.

## Build Backends

A backend turns the validated graph into runtime content. The project chooses one
per build, and every backend shares the same graph, change detection, build locks,
version pointers and failure rules. A version records its backend, and an update
only extends a baseline of the same backend.

The asset bundle backend plans bundles from the graph. Packing, partition
assignments and release indexing belong to it.

The content directory backend gives Unity only the explicit entries. Unity then
owns dependencies, deduplication and incremental work, and names every output file
by its content, so there is no bundle plan. All content of one build is remote
content. An explicit local entry is an error, because content that ships inside
the Player needs its own directory.

Both backends expose the same addresses, labels and sub-asset access, so project
code does not depend on the backend. Content from both can be loaded in the same
session.

## Identity, Ownership and Delivery

Content identity, physical asset paths, ownership and bundle assignment are
separate decisions. Identity and graph ordering must be deterministic; ambiguous
addresses, paths or ownership are graph errors, not backend repair opportunities.
The graph contains the complete current content and its transitive dependencies.
An explicit entry represents one standalone Unity asset; sub-assets must be
promoted before contribution.

Shared dependencies have one planned owner. A dependency used by both local and
remote content belongs to the immutable local baseline. Built-in content is
provided by Unity or the Player; excluded content is analysis-only. Neither is
emitted as an explicit dynamic content entry or exposed by the Editor mount.

Logical scopes express project identity, not physical bundle identity. Packing
preserves delivery location and scene/semantic boundaries. Size targets are soft:
an indivisible entry may exceed them. A baseline establishes the partition plan;
updates retain existing assignments rather than globally rebalancing unrelated
content. Deleted entries leave capacity, and additions use compatible capacity
or deterministic overflow partitions. A new baseline may rebalance the layout.

## Baselines, Updates and Cache Correctness

A baseline binds content to its toolchain, target, channel, load path and packing
configuration. Local content changes or incompatible configuration require a new
baseline. Remote content changes, including metadata and shared dependencies, expand to
all affected scopes automatically. Updates always analyze the complete graph.

The latest successful content version is the change-detection head. An unchanged
request produces no new update. The original baseline remains the reference for
Addressables content-state reuse; it must not be confused with that latest head.

Project-owned build inputs invisible to Unity's asset hashes participate in both
asset change detection and the cache identity of output containing those assets.
Ceres treats their digests as opaque input. They do not change ownership or
packing policy. Enabling or disabling this capability requires a baseline;
changing its values is incremental, and an absent map preserves ordinary builds.

Cache reuse must account for dependents and assets sharing old or current bundles,
including implicit copies. Addressables must not revert a newly written bundle
merely because Unity's asset hashes are unchanged. Repeated updates with the same
non-baseline input remain valid; returning all relevant inputs to baseline values
may reuse baseline output. Unity's content directory cache does not know these
opaque inputs, so that backend adds them to the identity of processed shaders. A
change processes shaders again and leaves other cached content alone, and inputs
seen before reuse their results. Baseline content-state files remain immutable, and
build-owned temporary resources are released and borrowed state is restored on every exit.

## Content Directory Versions

A baseline and its updates share one directory. The baseline stores all of its
files in archives. An update only adds archives with the files the directory does
not hold yet, and never changes or removes an archive that a version uses. A
client that has an earlier version therefore downloads only the archives it lacks.
An update keeps the player version of its baseline. A baseline for another player
version is a new version even when its content is unchanged, and then shares the
existing directory. A baseline does not share a directory that already holds the
archives of updates, because its own updates would replace them under the same
names.

A version names its archives, its catalog and the build that the catalog belongs
to. This record is the only pointer to the version. The catalog addresses content
by position within that build, so a mismatched pair must be rejected. The archives
of a version are complete before the version becomes visible, and a failed update
cannot change what an earlier version loads.

Loading checks that every archive is present and complete, mounts the directory
and registers the catalog. It does not rewrite the catalog or the archives, so an
installation can be moved as a whole. A mounted directory stays on its version for
the session, and selecting another version requires a restart. When several mounted
directories contain the same asset, the one mounted last supplies it to direct
loads, while dependencies come from the directory that refers to them. The project
therefore mounts its main content last, and registering its catalog first mounts
the content that the Player contains.

## Packages

A package is content that is installed on its own, such as a mod or an exported
character. It is one self-contained folder with a single version and has no
updates. Its identity comes from its owner, not from the build channel, so packages
and the main content of one project can be loaded together. Building a package does
not change the current version of any channel. Rebuilding replaces the generated
content and preserves unrelated files in the package.

Group exports follow each group's build inclusion setting unless the caller
selects the groups explicitly. Exporting a content directory reads existing
groups without creating them or changing their settings. Exported keys honor
the active group's settings for folder access, child addresses and labels.

The project loads packages before its main content so that the main directory
supplies shared assets. For a single asset of a given type, the main catalog
takes precedence over package catalogs at the same address, even for distinct
assets. Queries for all matches still combine results across catalogs.

Loading a package does not mount the content that the Player contains. That
content therefore also keeps priority for shared assets unless the project
already used it before the package was loaded.

Packages that contain asset bundles still load where the engine can read them.

## Artifacts, Releases and Storage

A successful build commits immutable artifacts with identity, dependency and
integrity information. A release is a catalog plus a direct map to those artifact
payloads, not a second copy of the bundles. Updated releases contain the complete
current source map, including unchanged bundles, without requiring traversal of
older release chains.

Deployment installs a release's catalog and referenced payloads. Editor catalog
projection and explicit standalone package materialization are separate consumers
of that release; indexing alone does not create a runtime-loadable installation.

Builds stage and validate output before committing it. Publication pointers change
atomically after success; a failed build cannot advance them, and an update does
not replace the baseline pointer. Identical content may reuse a validated artifact
identity. Concurrent writers to one platform output are excluded, and content
builds do not overlap other Unity build workflows in the same Editor process.

Storage cleanup preserves current content and all artifacts retained by active
releases, deployments or rollback policy. Preview and execution resolve the same
ownership boundaries; invalid references or paths outside managed storage stop
pruning. Cleanup failure does not invalidate an already committed build. A content
directory is kept while any retained version uses it, holds only the archives that
those versions list, and is removed after the versions that refer to it. File
handling, including long paths, preserves artifact integrity checks.

## Editor Content Lifetime

The Editor mount and built content expose the same explicit addresses and asset
set. Dependencies load through Unity naturally. Labels can merge catalog results;
conflicting identities cannot silently choose a different asset.

A project selects either the AssetDatabase mount or the runtime catalog for a
content source during a session. The mount lives for that session and is disposed
on exit, reload or shutdown. Shared providers remain available to other mounts;
the last owner releases its own support and restores borrowed Editor state.

## Validation

Validate deterministic graph identity and ordering, graph errors for ambiguous
addresses, paths or ownership, stable assignments across updates, no new update
for an unchanged request, cache invalidation for dependents and shared bundles,
pointer stability after a failed build, release completeness without older
release chains, cleanup that preserves retained artifacts, and parity between
the Editor mount and built content.

For content directories, also validate that an update adds only new files, that
earlier versions still load from the shared directory, that a catalog from another
version is rejected, and that changed opaque inputs reach the output.
