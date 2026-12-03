# Explicit typed construction for retained qualification intent. This deliberately
# does not use the console decoder or the receipt reader during typed execution.
function New-QualificationMining($m) {
    if($null-eq$m){return $null}
    [Decennium.Foundation.MiningSelectionRequest]::new($m.DepositVersionId,[string[]]$m.CategoryIds,$m.Ability,$m.Hurried,$m.FailureVictimPreference,$m.CriticalRecoveryPreference,$m.AssistantId)
}
function New-QualificationCommand($c) {
    $inventory=$null;$combat=$null;$advancement=$null;$ranged=$null;$suppression=$null;$formation=$null;$assignment=$null
    $harvest=$null;$prospecting=$null;$mapping=$null;$presence=$null;$rite=$null;$spell=$null;$guidance=$null;$sanctuary=$null;$invocation=$null;$consecrate=$null
    if($c.Inventory){$p=$c.Inventory;$inventory=[Decennium.Foundation.InventoryRequest]::new([Decennium.Foundation.RuleQuantity]::new($p.Amount.Numerator,$p.Amount.Denominator),$p.Destination,$p.Handling)}
    if($c.Combat){$p=$c.Combat;$combat=[Decennium.Foundation.CombatRequest]::new($p.TurnId,$p.WeaponId,$p.Stance,$p.Knockout,$p.Choice,$p.PressInstruction,$p.FeatureId)}
    if($c.Advancement){
        $p=$c.Advancement
        $advancement=switch -CaseSensitive ($p.ReceiptForm){
            'LegacyPair' {[Decennium.Foundation.CharacterAdvancementRequest]::new($p.FeatureOne,$p.FeatureTwo)}
            'Features' {[Decennium.Foundation.CharacterAdvancementRequest]::new([string[]]$p.FeatureIds)}
            'AsiFeat' {[Decennium.Foundation.CharacterAdvancementRequest]::new([string[]]$p.FeatureIds,[Decennium.Foundation.CharacterAbility[]]$p.AsiAbilityIncreases,$p.FeatId)}
            'ClericSettlement' {[Decennium.Foundation.CharacterAdvancementRequest]::new([string[]]$p.FeatureIds,$p.InvocationPath,$p.EarnedSpell)}
            default {throw 'Unbound advancement form in qualification intent.'}
        }
    }
    if($c.Ranged){$p=$c.Ranged;$ranged=[Decennium.Foundation.RangedRequest]::new($p.TurnId,$p.WeaponId,$p.AmmoLotId,$p.Amount)}
    if($c.SuppressionFire){$p=$c.SuppressionFire;$suppression=[Decennium.Foundation.SuppressionFireRequest]::new($p.TurnId,$p.WeaponId,[string[]]$p.TargetIds)}
    if($c.DefensiveFormation){$p=$c.DefensiveFormation;$formation=[Decennium.Foundation.DefensiveFormationRequest]::new($p.TurnId,[string[]]$p.RecipientIds)}
    if($c.ExpeditionAssignment){$p=$c.ExpeditionAssignment;$assignment=[Decennium.Foundation.ExpeditionAssignmentRequest]::new($p.Procedure,$p.TargetId,$p.DestinationId,(New-QualificationMining $p.MiningSelection))}
    if($c.HarvestSelection){$p=$c.HarvestSelection;$harvest=[Decennium.Foundation.HarvestSelectionRequest]::new($p.ManifestVersionId,[string[]]$p.CategoryIds,$p.FailureVictimPreference,$p.CriticalRecoveryPreference)}
    if($c.ProspectingExposure){$p=$c.ProspectingExposure;$prospecting=[Decennium.Foundation.ProspectingExposureRequest]::new($p.ExposureId,$p.CauseId)}
    if($c.RouteMappingWork){$mapping=[Decennium.Foundation.RouteMappingWorkRequest]::new([string[]]$c.RouteMappingWork.AssistantIds)}
    if($c.IntimidatingPresence){$presence=[Decennium.Foundation.IntimidatingPresenceRequest]::new([string[]]$c.IntimidatingPresence.TargetIds)}
    if($c.HealingRite){$rite=[Decennium.Foundation.HealingRiteRequest]::new($c.HealingRite.CurePreference)}
    if($c.SpellCast){$p=$c.SpellCast;$spell=[Decennium.Foundation.SpellCastRequest]::new($p.SpellId,$p.FocusItemId,$p.WillingTarget,$p.ElectFocusedDc)}
    if($c.Guidance){$guidance=[Decennium.Foundation.GuidanceChoice]::new($c.Guidance.EffectId)}
    if($c.SanctuaryResponse){$p=$c.SanctuaryResponse;$sanctuary=[Decennium.Foundation.SanctuaryResponseRequest]::new($p.Kind,$p.TargetId)}
    if($c.DivineInvocation){$p=$c.DivineInvocation;$invocation=[Decennium.Foundation.DivineInvocationRequest]::new([string[]]$p.TargetIds,$p.CureTargetId,$p.CurePreference)}
    if($c.Consecrate){$consecrate=[Decennium.Foundation.ConsecrateRequest]::new($c.Consecrate.X,$c.Consecrate.Y)}
    [Decennium.Foundation.Command]::new($c.Id,$c.Actor,$c.ExpectedRevision,$c.Kind,$c.Target,$c.X,$c.Y,$inventory,$combat,$advancement,$ranged,$c.OverwatchRider,$suppression,$formation,$assignment,$harvest,(New-QualificationMining $c.MiningSelection),$prospecting,$mapping,$presence,$rite,$spell,$guidance,$sanctuary,$invocation,$consecrate)
}
function New-QualificationSession([string]$factory) {
    $method=[Decennium.Foundation.Laboratory.ConnectedExpeditionSession].GetMethod($factory,[Reflection.BindingFlags]'Public,Static')
    if($null-eq$method){throw 'Unregistered qualification factory.'}
    $arguments=[Collections.Generic.List[object]]::new()
    foreach($parameter in $method.GetParameters()){
        $value=switch($parameter.ParameterType.Name){
            'ClericInitialSelection' {[Decennium.Foundation.Laboratory.ClericInitialSelection]::AuthoredExample()}
            'ClericRepertoireSelection' {[Decennium.Foundation.Laboratory.ClericRepertoireSelection]::AuthoredExample()}
            'ClericMilestoneDeclaration' {[Decennium.Foundation.ClericMilestoneDeclaration]::AuthoredExample()}
            'BishopEntryRecord' {[Decennium.Foundation.BishopEntryRecord]::Announced()}
            default {if(!$parameter.HasDefaultValue){throw 'Unbound qualification factory parameter.'};$parameter.DefaultValue}
        }
        $arguments.Add($value)
    }
    $method.Invoke($null,$arguments.ToArray())
}
