# Guidance cast-history clarification

Observed in the existing Unity Rules Engine Development Part 3 window on 2026-12-01 UTC. [Same review chat](https://chatgpt.com/g/g-p-67f17555a8dc8191a2b5b81e6d8adc12-dungeon-crawler/c/6afc835f-7e18-83e9-abab-c586b2dcc107).

Exact visible response:

Concur with that exact five-field policy for Guidance. I inspected correction 3, the cast-effect bindings and native Guidance handling at 6bcf9c11.

Keep these keys fixed Withheld, without values or protected causes:

cast.effect.end.reason
cast.effect.end.at
cast.effect.end.cause
cast.effect.end.revision
cast.effect.recorded-present-now

Select this treatment from the already-authorized Guidance spell identity before examining ending/use records, consistently across active, consumed, expired, missing-record and technical-fallback cases. Withholding only when the actual consumer was Hide would expose the protected distinction through availability.

This follows
correction 3’s explicit prohibition on effect-end, boolean and absence disclosures. I found no narrower settled exception for these five cast-history fields. Separately authorized Search/stabilization consumption remains on its own route; it does not change their availability.

Original permitted effect identity/start/expiry/concentration metadata and existing current Guidance views retain their existing predicates. In particular, recorded-present-now is a new cast-linked lifecycle field, not permission to broaden the preserved current-benefit view.

Your cause distinction is also correct:
native validation explicitly recognizes life-ending and condition-operation identities. Keep those as internal event proof. Any public receipt identity requires the actual receipt binding and independent cause authorization; never relabel the synthetic event ID as a command receipt.

This was source/contract inspection only, with no candidate implementation inspection or test execution.

Codex concurs. This clarifies FIELD_POLICY_DECISIONS_05 correction 3; it does not change gameplay or constitute runtime acceptance. Raw browser text retained locally at engine/artifacts/admitted-command-surface/cast-facts/GPT_GUIDANCE_POLICY.txt; SHA256 7f8afd5e9d53ae28cd237a30aeaff7ca9fb8758b624c56323958a8139f49080e.
