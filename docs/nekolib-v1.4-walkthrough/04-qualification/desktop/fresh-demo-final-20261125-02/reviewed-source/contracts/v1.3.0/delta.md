# Catalog provenance, cache and integration contract v1.3.0

Candidate checkpoint before HTTP adapters or device I/O. The accepted v1.2.1 headless services remain the authority for finance, roles, holds, attempts, D10 and outbox. The same single owner implements both stores and adapters. Historical v1 DDL, accepted outputs and qualification packets are retained.

## Resource and locale identity

ProductSnapshot retains ProductId and provider/ruleset/actual-collection/index. Its defensively copied CatalogVariants list holds immutable per-requested-locale snapshots. Source names/descriptions and served Content-Language are independent of requested language; missing served language stays unknown. Each variant records URL, content SHA-256, source revision, fetch UTC, bounded typed attributes, image URL/hash/relative cache key/media type/dimensions/status and attribution status/notice. No claim of artwork license verification follows from API availability.

CatalogVariantRow has stable VariantId and a real unique (ProductId,RequestedLanguage) key. CatalogAttributeRow has stable AttributeId and a real unique (VariantId,Name) key. Both are declared exactly in Schema/CatalogSchemaRows.cs, AccessUpgradeV2.sql and SqlUpgradeV2.sql; full new-store DDL is AccessV2.sql/SqlV2.sql. SQL's corresponding Dmp tables belong to the imported master and are global source records, not terminal financial projections. The Access copies are one verified local activation. The last complete variant for each requested locale is retained; refreshing one never deletes another locale. Original financial event schema/version and ProductRow projection shape remain unchanged.

Attributes are source data, separately normalized, never a saved financial state blob. Limits are 64 attributes, 100-character names and 32768-character values, with Text/Number/Boolean/Structured kinds. Monster HP and all six abilities, spell level/school and equipment/magic-item fields are materialized. A source attribute may retain a bounded structured JSON value; validation applies before SQL/local mutation. Individual exemplar overrides stay separate.

Source JSON is bounded to 1 MiB. Verified image bytes are at most 5 MiB, dimensions at most 4096 each and at most 16 million pixels. Cache references are content-addressed relative keys, resolved and checked under the application-owned root; neither SQL nor a provider can supply an arbitrary local path. Bytes must exist and match hash/type/dimensions before an image is activated as Verified. Missing/unusable art has explicit placeholder status; no remote image is required for a sale. The approved local price, wallet and physical stock are never imported from source/master.

## Explicit v1 to v2 upgrade

Opening an existing v1 store does not silently upgrade/reset it. An explicit maintenance route must own both the database-path lease and global TerminalId lease throughout inspection, candidate copy, validation and replacement. It uses a gateway directly against the maintenance candidate, not a competing AccessStore writer. Close all candidate/original provider handles before replacement, retain a paired compatible identity-key backup and original DB, and replace atomically on the same volume. A failure/interruption before replacement leaves v1 authoritative; a completed replacement leaves validated v2 plus its v1 backup. Keys/password/roles, balances/holds/Unknown/stock and pending original event bytes remain unchanged. Failure candidates are retained separately. Fresh databases use full v2 DDL and fingerprint.

SQL v2 is installed by the own demo provisioner/maintenance principal in an explicit transaction, checking the original marker/fingerprint before additive DDL and marker update. The runtime application login gains only scoped table DML, never DDL/server authority. A populated v1 fixture with balance/hold/Unknown/outbox must pass upgrade/reopen/convergence tests. No unrelated database is migrated, and the shared server remains running.

## HTTP and physical boundary

ICatalogDiscoverySource exposes typed category/level queries and validated returned member links. Requests are anonymous D&D SRD 2014 GETs through the documented NekoLib.Http endpoint/catalog/client; the consumer owns client, budgets, retry/backoff and verified media cache. Preserve last complete catalog on 404/429/timeout/malformed/oversized failures; fixtures inject those faults rather than exhausting the live provider.

Serial codecs/adapters use documented NekoLib.Devices. Wire addresses are zero-based: PCB-A 0..15, PCB-B row*5+column 0..24. Spring sends one timed LIGHT at 2500 ms per unit; Locker sends one LED_SET at 7500 ms. One outstanding command per board, correlation/readiness and ACK-based monotonic pacing precede real actuation. Transport probes/fences are distinct from actuation. No retry after possible dispatch; no probe resolves Unknown.

ASCII has no nonce. An inconclusive fence/crash cannot manufacture correlation from a later typed ID. The adapter remains unavailable until an externally established fresh/reset session is evidenced; byte/ordering proof and persisted quarantine must be documented before device qualification. PCB-B ACK checks sequence plus opcode; framing NAK cmd=0 is not business NoEffect. Golden/substitute/real-pair/real-emulator classifications remain distinct.

Full WPF import/operations/UI remain for their following wave; this packet does not claim native product-flow acceptance.
