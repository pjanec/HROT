<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 what it teaches · §4 the chain built in the editor and the answer key (§3 is the first, partial walk)
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R96 (this row, CE-13282)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_11.md — batch 11 row 4 (dispatched at `c3f1a9ee94`)
  - docs/presentation/tutorials/TUTORIAL_T93_Orders_And_Commanders.md — the single order; this row is the CHAIN of them
-->
# T106 — Calling for help  *(batch 11 row 4, CE-13282)*

## 1 · ⭐ What it teaches — **nobody calls the strike; a CHAIN does**

⭐⭐ T93 taught one order from one commander. ⭐⭐⭐ **This row is four parties in a row, and each model names every link:**

| | |
|---|---|
| ⭐⭐⭐ **spotter → HQ → mortars → aircraft, all asserted** | `uc-request-chain` (20 entities): *the spotter runs **`SpotForFire`*** → *the HQ runs **`SupportCommand`*** → ***mortar rounds land*** → *the HQ sends the Apache on an **armed search** (`AirArmedSearch`)* · and the platoon is defending throughout (`PlatoonDefend`) |
| ⭐⭐⭐ **and the ORDER of the chain is itself a row** | `sr-call-for-fire`: **`R nothing is sent before the mortar's first launch`** ⇒ ⛔ a cluster of helpers that happened to arrive would FAIL — ⭐ the call must *cause* the help |
| ⭐⭐ **the help fits the caller** | the same model: *the HQ sends the **Swift** to support by fire* → *the Swift's guns fire **AT the mortar** within 60 s* ⇒ ⭐ a gunboat for a coastal call, an Apache for armour |
| ⭐ **air defence answers first, and a crisis buys the reserve** | `uc-a10-zu23-dry` · `uc-reinforce-dry` |

## 2 · ⭐⭐ INVENTORY

⭐ **Graph:** `search_graph {"name_pattern":".*SupportCommand.*|.*SpotForFire.*|.*CallForFire.*","label":"Class"}` → **9**:
**`SupportCommandBehavior`** (**68-514** — the largest behaviour any tutorial in these two batches touches) with its blackboard, and the
`SpotForFire` family: **`SpotForFireBehavior`** (37-102), `…Blackboard`, **`SpotForFireOrder`** (158-192), `SpotForFireParams`.
⇒ ⭐⭐ **the asker and the answerer are SEPARATE behaviours** — `SpotForFire` *requests*, `SupportCommand` *decides* — ⭐ which is why the models can
assert the order of events: two parties, two behaviours, one causal row between them.
⛔ **No `CallForFire` class** — the scenario's name is the ACT, not a type.
⚠ `label:"Class"` hides structs, fields and rules; the HQ's choice of *which* asset to send is almost certainly data + a rule, ⛔ not established here.

### ⚠ Models — **3 of 4** *(tree level with behaviors)*

| | |
|---|---|
| ✅ **`sr-call-for-fire` 10/10** | ⭐⭐ including **`nothing is sent before the mortar's first launch`** — the causal row holds |
| ✅ `uc-request-chain` **5/5** | spotter → HQ → mortars → the Apache on armed search |
| ✅ `uc-a10-zu23-dry` **2/2** | |
| ⛔ `uc-reinforce-dry` **2/4** | the HQ runs `SupportCommand` and the platoon defends — ⛔ but **the reserve is never sent** and never joins |

⇒ ⭐⭐ **The same HQ sends the Apache and the Swift but never the reserve squad** ⇒ the gap is one asset class, not the deciding.
⭐ §1's first three lessons are fully carried; the *free reserve* lesson is ⏳ (noted to behaviors).

## 3 · Takes — ⭐ **walked `2026-12-27`**

⭐ Answer key: **`scenarios/tutorials/tut-106-calling-for-help`** on **`demo-city`** *(the models' own terrain)*.

| # | | the take | what the editor answered |
|---|---|---|---|
| 106.1 | ✅ | **Place the HQ** — `Infantry Platoon` (TKB **305**) | the same type the models use for **both** the HQ and the defending platoon ⇒ ⭐ what makes it an HQ is **what it is told**, not what it is |
| 106.2 | ⚠ | **Look for "what he does" on the Brain tab** | the section is there — `Assign: what he does, SOP, ROE` — but it publishes only **`Fire · Reactions · Force · Incendiary`** *(the SOP/ROE half)*; ⛔ no behaviour picker among the fields |
| 106.3 | ⭐⭐⭐ | **…because the chain is ordered, not configured** | the platoon's **Orders** picker offers **35** tasks including **`Support command`**, `Platoon support by fire`, `Defend`, `React to fire from building` ⇒ ⭐⭐ **an HQ is given its job the same way a rifleman is given his** |
| 106.4 | ⭐⭐⭐ | **Read `Support command`'s fields** | **`Air defence · Air defence fresh · Reserve · Drone strike delay`** |

### ⭐⭐ Take 106.4 bears directly on this row's RED

⛔ `uc-reinforce-dry` fails *"the HQ sends the reserve"* while the same HQ **does** send the Apache and the Swift.
📐 **Measured:** `Support command` takes an explicit **`Reserve`** field — and **both** models pass **empty params** (`Behavior.Params = {}`).
⇒ ⭐ **a concrete place to look**: the HQ may never be told *which* unit is its reserve, while air support needs no such naming.
⚠ **Offered as a LEAD, not a diagnosis** — empty params may simply mean defaults, and the reserve may be meant to be discovered. ⭐ Passed to behaviors.

⭐ 20 entities per model — ⚠ **the largest cast of batch 11**, so the walk authors the CHAIN, not the men: a spotter with `SpotForFire`, an HQ with
`SupportCommand`, and the assets it may send. ⭐ T93 §3's Orders-tab recipe applies unchanged.

## 4 · ⭐ Takes — **the chain built in the editor, `2026-12-29`** *(ui)*

Answer key `scenarios/tutorials/tut-106-calling-for-help` on `demo-city`: **⭐ **PASS 8 / 8**, golden recorded (`2026-12-29`): the chain built in the editor: spotter, battery, defending platoon, HQ and its Apache; the Apache is tasked only after the guns fire (15 s)**

| # | type | the take (on screen) | subtitle |
|---|---|---|---|
| 106.5 | 🖥 | `Add Entity ▸ Friendly...`: **Infantry Platoon** twice — the first is the HQ, the second the line | one type, two jobs |
| 106.6 | 🖥 | **Orders ▸ + Add task ▸ Support command** on the first, **Defend** (Position: Pick Map) on the second | an HQ is what you tell it to be |
| 106.7 | 🖥 | `Add Entity`: **AH-64 Apache**; in the **ORBAT drag** the line platoon and the Apache onto the HQ | the HQ can only send what it commands |
| 106.8 | 🖥 | `Neutral ▸ Insurgent` 150 m north, `Hostile ▸ Artillery Battery` 2 km west | a spotter and his guns |
| 106.9 | 🖥 | the spotter: **Orders ▸ Spot for fire** — Battery: **pick the battery**, Rounds 2 | he does the calling |
| 106.10 | 🎬 | **Preview**: the guns fire at 9 s; the line platoon hears the launch and spots it | nobody was told where the guns are |
| 106.11 | 🎬 | the **Reports** window: Spot ▸ Request FireSupport ▸ the HQ; at 15 s the Apache leaves | the call causes the help |

### The weak spots — each shown, none hidden

| what you see | why | its scenario |
|---|---|---|
| **no reserve squad** — an HQ in this scene, or in the model, does not send one | `uc-reinforce-dry` is red (2 of 4), noted to behaviors | `uc-reinforce-dry` ⏳ |
| **no gunboat in this scene** — `demo-city` has no water; the same gestures on a coast give it | the Watch part plays `sr-call-for-fire` (10 / 10) | `sr-call-for-fire` |
| air defence first is not built here | it needs a plane and a ZU-23; shown by its model | `uc-a10-zu23-dry` (2 / 2) |
| the battery is three self-propelled guns, not the model's two 81 mm mortars | the picker has no mortar unit; the request chain is the same | `uc-request-chain` |

**Finding, fixed:** **CE-6697** — a commander holding five or more heard launches relayed all of them every frame and lost its FireSupport
request from the full outbox; in the editor the HQ then never answered. Fixed (`FDP/Toolkits/Fdp.Toolkits/Squad/Command`).
