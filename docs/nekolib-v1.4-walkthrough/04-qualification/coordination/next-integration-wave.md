# Prepared next wave: real catalog and controller integrations

Status: ACTIVE after corrected Core/Data acceptance on 2026-11-25T00:34:50.9706380Z. Owner remains consumer_owner, sole implementation executor and permanent Core/Data schema owner. Do not start this wave concurrently with an unfinished code packet.

## Outcome

Connect the qualified durable application services to actual NekoLib.Http D&D 2014 import/cache and NekoLib.Devices serial adapters, with separate codec/substitute/paired-port/real-emulator evidence. Keep GUI product work for the following Desktop/operations wave; console integration drivers are qualification tooling, not a second deployed product. Real actuation is allowed only after the coordinator releases the validated local-invariant gate.

Read hardware-review-notes.md and desktop-http-review-notes.md in this coordination directory, the handoff D/F, accepted contracts and public package docs/XML. Preserve existing outputs/failed attempts and exact previously qualified publications.

## Catalog and persistence

Implement typed anonymous JSON GET through NekoLib.Http using the selected D&D 5e SRD 2014 base and pt-BR preference. Follow validated same-origin returned category member URLs into their actual equipment/magic-items/monsters/spells collections. Demonstrate potion category -> magic-item member, a level-one spell and goblin. Preserve one provider/ruleset/collection/index identity across locale changes; requested and served language are separate.

Extend the same data owner's versioned schema/DTO packet for resource-specific attributes, source URL/content hash/revision and locale snapshots, image provenance/hash/cache reference and attribution status. The bare ProductSnapshot fields are not enough to claim imported goblin HP/attributes. SQL owns the imported master; Access activates a complete verified cache without overwriting local approval/price/wallet/stock. Import/approval adds zero physical stock. Exemplar identity and local overrides remain separate. Spell physical representation remains pending, so import may succeed but allocation/sale must reject until configured.

Use bounded owned HTTP/media clients, JSON and media size limits, actual Content-Language, validated image type/dimensions and atomic hash caching. Preserve the last verified catalog on 404/429/timeout/malformed/oversized failures; exercise those with handlers/fixtures instead of exhausting the live API. Missing/unusable artwork has a local placeholder. Offline cache and image behavior must be executable, not a raw GET proof. Actual WPF import-path acceptance follows in the next wave.

## Devices and simulator

Reuse the existing verified v1.2.1 ZIP, public README/protocols and manifest at the original handoff dependency path. Do not redownload or inspect source/PDB/internal tests. Extract only the compiled release inputs. Public CLI supports --serial --com-a COM5 --com-b COM4 --power all --no-main; it shows board windows, and is not a headless emulator. Product test windows remain limited to one at physical (2700,-200) whenever launched.

Qualify COM5<->COM6 (A) and COM4<->COM3 (B) rather than trusting registry metadata. Settings 115200/8-N-1/no handshake. Never stop unrelated processes, change drivers/security/Secure Boot or fall back silently to TCP. A missing/busy real pair remains explicitly blocked while independent lanes proceed.

Implement consumer codecs/framing/correlation through the documented NekoLib.Devices transport seam. Golden vectors, bounded split/coalesced/noisy/CRC/length/sequence/opcode cases, wrap and quarantine precede real runs. One outstanding command per PCB and one actuation per unit. Spring 2500ms per accepted pulse with actual ACK-based monotonic pacing; Locker 7500ms cycle with established-opening settlement and conservative reuse. No automatic withdrawal retry, including after timeout/crash/reconnect. Read-only probe/resynchronization byte counts are separate from actuation count.

Unknown retains holds and blocks its slot. Proven NoEffect requires actual pre-send or protocol-defined no-effect proof; generic errors/late/mismatched replies cannot become success. Preserve original evidence/marker when ACK was received but local commit fails. Typed identity readiness/fencing never settles an Unknown attempt.

Run real accepted Spring multi-unit and Locker integration through durable services on disposable actual stores, plus denial/empty/credit/partial/timeout/reconnect/late-reply cases with dependency boundaries correctly labeled. Some injected peer faults may require a substitute peer on real ports; do not call that corrected-emulator behavior. Capture timestamped bytes, protocol/profile/address/duration, emulator hash/PID, actual port mapping and before/after ledger/holds/stock/outbox/SQL receipts. Do not run upstream scenario suites.

## Closeout

Deliver qualification/integrations/final-report.md, classified matrix, commands, exact source/schema/managed-output hashes, run manifests and retained failures. Clean only owned consumer/Host/emulator/serial sessions and stop all writers. Report real vs substitute vs blocked separately. Independent review will replay before full WPF/operations integration. No push or publication. Code/docs English, UI Portuguese. Read isolation remains NOT ESTABLISHED and full audit UNKNOWN.

