param([Parameter(Mandatory)][string]$CompiledRun,[string]$Name='focus')
$ErrorActionPreference='Stop'
foreach($part in 'Core','Persistence','LabModel','HeadlessTests'){Add-Type -Path (Join-Path $CompiledRun "Decennium.Foundation.$part.dll")}
$items=@('campfire_warden_observation','campfire_warden_stores','campfire_warden_fronts','campfire_warden_challenge','campfire_pincer_ambush','campfire_scouted_staging','campfire_guardian_native','campfire_protective_native','campfire_commander_assessment_opportunity','campfire_shot_preview_math','campfire_shot_preview_native')
$items+=@("campfire_healing_actual_injury_pays_source_costs_and_selected_riders","campfire_healing_full_hp_and_actual_rp_exhaustion_do_not_trigger_riders","campfire_healing_positive_base_caps_later_riders_but_consumes_mercy","campfire_healing_mercy_genuine_selected_recipient_respects_ten_feet","campfire_healing_source_self_and_real_twenty_foot_aura_boundary","campfire_healing_real_dying_stable_revival_preparation_continuation_five_paths","campfire_healing_mercy_pending_zero_selection_authority_and_version_boundaries","campfire_healing_strict_integrity_and_genuine_mercy_range_reentry","campfire_healing_mechanical_named_cures_are_explicitly_unearned_component_controls","campfire_healing_mechanical_corrupted_adjusts_every_recovery_and_consumes_zero_mercy","campfire_healing_mechanical_necrotic_uses_strongest_dr_separate_round_allowance","campfire_lay_on_hands_genuine_elected_points_caps_and_zero_gain","campfire_lay_on_hands_genuine_shared_mercy_across_actual_actor_turns","campfire_lay_on_hands_genuine_pool_exhaustion_and_touch_authority","campfire_lay_on_hands_genuine_authorized_living_nonally_and_restore","campfire_lay_on_hands_genuine_dying_stable_recovery_and_five_paths","campfire_lay_on_hands_strict_pool_recipient_cure_and_mercy_forgeries","campfire_lay_on_hands_mechanical_poison_cure_corrupted_and_dead_controls")
$custom=Join-Path $PSScriptRoot ($Name+'.list')
if(Test-Path $custom){$items=@(Get-Content $custom|Where-Object {$_})}
$run=New-Item -ItemType Directory -Path "$PSScriptRoot/$Name"
$results=@()
foreach($item in $items){
    $case=[Decennium.Foundation.Tests.FoundationCases]::Run($item,(Join-Path $run.FullName $item))
    $results+=$case
    "$($case.Passed) $item $($case.Error)"
    $results|ConvertTo-Json -Depth 6|Set-Content -LiteralPath (Join-Path $run.FullName 'cases.json') -Encoding utf8
}
if($results.Count -ne $items.Count -or @($results|Where-Object {!$_.Passed}).Count){throw 'Focused failures'}




