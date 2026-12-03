# The invalid denominator is a genuine rejected request, but earlier work or
# tactical guards retain native priority. Exact InvalidRequest is separately
# asserted in the existing known-clear operator result case.
function Assert-AdmittedClockGuardPriorityV1($read,$write){
    Require ($read.Disposition-ceq'Unavailable'-and!$read.Admissible `
        -and$read.MatchingReceiptRevision-eq$null `
        -and$write.Disposition-ceq'Rejected'-and$write.Legacy.Response-ceq'Unavailable' `
        -and$write.CoreExecutionReached-and$write.MatchingReceiptRevision-eq$null `
        -and$write.DetailAvailability-ceq'Available'-and$write.Facts.Count-eq0 `
        -and$null-ne$read.Diagnostic-and$null-ne$write.Diagnostic `
        -and$read.Diagnostic.Code-ceq$write.Diagnostic.Code `
        -and$read.Diagnostic.Code-notin@('ProjectionUnavailable','ExecutionUnavailable')) 'Clock denial lost native priority, public parity, or atomic rejection.'
    if($read.Diagnostic.Code-ceq'RequestUnavailable'){
        Require ($null-eq$read.Diagnostic.Stage-and$read.Diagnostic.StageAvailability-ceq'Withheld' `
            -and$null-eq$read.InitialEligibility-and$null-eq$read.CommitFeasibility `
            -and$null-eq$write.Diagnostic.Stage-and$write.Diagnostic.StageAvailability-ceq'Withheld') 'Protected clock denial disclosed native stage or eligibility.'
    }else{
        Require ($read.Diagnostic.Stage-ceq'NativeEligibility'-and$read.Diagnostic.StageAvailability-ceq'ObservedCurrent' `
            -and$read.InitialEligibility-eq$false-and$null-eq$read.CommitFeasibility `
            -and$write.Diagnostic.Stage-ceq'NativeEligibility'-and$write.Diagnostic.StageAvailability-ceq'Immediate') 'Informative clock denial lost its actual initial guard stage.'
    }
}

# Qualification controls use the same public endpoints as the selected execution
# path. Receipt decoding here is solely for negative/idempotency probes, never
# construction of the typed path's positive gameplay commands.
function Test-AdmittedCheckpointControls([long]$revision){
    $before=$codec.Encode((State));$checks=[Collections.Generic.List[string]]::new()
    $originalReceiptChecks=[Collections.Generic.List[object]]::new()
    function Unchanged {Require ([Linq.Enumerable]::SequenceEqual[byte]($before,$codec.Encode((State)))) 'Checkpoint control changed canonical state/RNG/receipts.'}
    function Probe($command,[string]$op,[string]$seat='',[long]$observation=$revision){
        $request=@{op=$op;command=(CommandWire $command)}
        if($seat){$request.seat=$seat}
        if($op.StartsWith('assess-')-or$op.StartsWith('explain-')){$request.expectedObservationRevision=$observation}
        $result=InvokePath $request $command;Unchanged;return $result
    }
    $clock=[Decennium.Foundation.Command]::new(('qualification.observation.'+$revision),'TEST_ONLY.actor',$revision,'AdvanceClock','',1,1)
    $staleObservation=Probe $clock 'assess-session-v1' '' ($revision+1)
    Require ($staleObservation.Disposition-ceq'StaleObservation'-and$staleObservation.Diagnostic.Code-ceq'ObservationRevisionStale') 'Observation fence control failed.'
    $checks.Add('operator-stale-observation')
    $stale=[Decennium.Foundation.Command]::new(('qualification.stale.'+$revision),'TEST_ONLY.actor',($revision+1),'AdvanceClock','',1,1)
    $read=Probe $stale 'assess-session-v1';$write=Probe $stale 'submit-session-v1'
    Require (!$read.Admissible-and$read.Diagnostic.Code-ceq'CommandRevisionStale'-and$write.Legacy.Response-ceq'StaleRevision') 'Stale command control failed.'
    $checks.Add('operator-stale-command-rejection')
    $invalid=[Decennium.Foundation.Command]::new(('qualification.invalid.'+$revision),'TEST_ONLY.actor',$revision,'AdvanceClock','',1,0)
    $read=Probe $invalid 'assess-session-v1';$write=Probe $invalid 'submit-session-v1'
    Assert-AdmittedClockGuardPriorityV1 $read $write
    $checks.Add('operator-invalid-denominator-native-priority-rejection')
    $operatorReceipt=@((State).Receipts|Where-Object Principal -CEQ 'TEST_ONLY.session-operator'|Select-Object -Last 1)
    if($operatorReceipt.Count){
        $operatorPrior=[Decennium.Foundation.CommandHistory]::Read($operatorReceipt[0])
        $read=Probe $operatorPrior 'assess-session-v1';$write=Probe $operatorPrior 'submit-session-v1'
        Require ($read.Disposition-ceq'AlreadyCommitted'-and$write.Legacy.Response-ceq'Duplicate') 'Operator exact retry failed.'
        $wire=CommandWire $operatorPrior;$wire.ExpectedRevision=[long]$wire.ExpectedRevision+1
        $operatorConflict=New-QualificationCommand $wire
        $read=Probe $operatorConflict 'assess-session-v1';$write=Probe $operatorConflict 'submit-session-v1'
        Require (!$read.Admissible-and$read.Diagnostic.Code-ceq'CommandIdentityConflict'-and$write.Legacy.Response-ceq'CommandIdConflict') 'Operator conflict control failed.'
        $checks.Add('operator-exact-retry-and-conflict')
    }else{$checks.Add('operator-retry-not-applicable-no-operator-receipt')}
    $receipt=@((State).Receipts|Where-Object Principal -CEQ 'TEST_ONLY.host'|Select-Object -Last 1)
    if($receipt.Count){
        $prior=[Decennium.Foundation.CommandHistory]::Read($receipt[0])
        $read=Probe $prior 'assess-v1' 'Player';$write=Probe $prior 'submit-v1' 'Player'
        Require ($read.Disposition-ceq'AlreadyCommitted'-and$read.MatchingReceiptRevision-eq$receipt[0].Revision-and$write.Legacy.Response-ceq'Duplicate') 'Authorized exact retry failed.'
        $checks.Add('player-exact-retry-no-second-effect')
        $wire=CommandWire $prior;$wire.ExpectedRevision=[long]$wire.ExpectedRevision+1
        $conflict=New-QualificationCommand $wire
        $read=Probe $conflict 'assess-v1' 'Player';$write=Probe $conflict 'submit-v1' 'Player'
        Require (!$read.Admissible-and$read.Diagnostic.Code-ceq'CommandIdentityConflict'-and$write.Legacy.Response-ceq'CommandIdConflict') 'Conflicting receipt identity control failed.'
        $checks.Add('player-conflicting-identity-rejection')
    }else{
        $prior=[Decennium.Foundation.Command]::new(('qualification.revoked.'+$revision),'TEST_ONLY.actor',$revision,'BeginWorldStep','walk',1,0)
        $checks.Add('exact-retry-not-applicable-no-player-receipt')
    }
    # Select the causal branch receipt explicitly; latest-player receipt controls
    # above do not prove a retry after source range or goods-title visibility loss.
    function CheckOriginalReceipt($originalReceipt,[string]$label){
        $original=[Decennium.Foundation.CommandHistory]::Read($originalReceipt)
        $read=Probe $original 'assess-v1' 'Player'
        $write=Probe $original 'submit-v1' 'Player'
        $history=Probe $original 'explain-v1' 'Player'
        Require ($read.Disposition-ceq'AlreadyCommitted'-and$read.MatchingReceiptRevision-eq$originalReceipt.Revision `
            -and$write.Disposition-ceq'Duplicate'-and$write.Legacy.Response-ceq'Duplicate' `
            -and$write.MatchingReceiptRevision-eq$originalReceipt.Revision `
            -and$write.BeforeObservationRevision-eq$revision-and$write.AfterObservationRevision-eq$revision `
            -and$write.DetailAvailability-ceq'Available' `
            -and$history.Disposition-ceq'Available'-and$history.DetailAvailability-ceq'Available' `
            -and$history.MatchingReceiptRevision-eq$originalReceipt.Revision `
            -and$history.OperationId-ceq$originalReceipt.Id-and$history.ObservedRevision-eq$revision) "Original receipt V1 controls failed: $label"
        $checks.Add($label)
        $originalReceiptChecks.Add(@{control=$label;id=$originalReceipt.Id;kind=$original.Kind.ToString();receiptRevision=$originalReceipt.Revision;
            observedRevision=$revision;assessment='AlreadyCommitted';submission='Duplicate';explanation='Available';canonicalUnchanged=$true})
        return @{command=$original;history=$history}
    }
    if($revision-eq7-and$plan.routeIds-contains'MW-FillRangeRetry'){
        $originalFill=@((State).Receipts|Where-Object{$_.Principal-ceq'TEST_ONLY.host'-and$_.Id-ceq'retry-original-fill'})
        Require ($originalFill.Count-eq1-and$originalFill[0].Revision-eq1) 'Range retry plan lost its original fill receipt.'
        $fill=[Decennium.Foundation.CommandHistory]::Read($originalFill[0])
        Require ($fill.Kind-eq'StartWaterFill'-and$fill.Actor-ceq'TEST_ONLY.companion' `
            -and$fill.Target-ceq'TEST_ONLY.clean-pool'-and$fill.Inventory.Destination-ceq'TEST_ONLY.companion-skin' `
            -and$fill.Inventory.Amount.Numerator-eq1-and$fill.Inventory.Amount.Denominator-eq2) 'Original fill source binding changed.'
        $work=$session.ObserveWork('Player',$fill.Actor);Unchanged
        Require (@($work.Filling|Where-Object SourceId -CEQ $fill.Target).Count-eq0) 'Original-fill retry control did not leave the source range.'
        $null=CheckOriginalReceipt $originalFill[0] 'original-fill-retry-after-source-range-loss'
        $wire=CommandWire $fill;$wire.Inventory.Amount.Numerator=3;$wire.Inventory.Amount.Denominator=4
        $changed=New-QualificationCommand $wire
        $read=Probe $changed 'assess-v1' 'Player';$write=Probe $changed 'submit-v1' 'Player';$history=Probe $changed 'explain-v1' 'Player'
        Require ($read.Diagnostic.Code-ceq'CommandIdentityConflict'-and$write.Legacy.Response-ceq'CommandIdConflict' `
            -and$history.Diagnostic.Code-ceq'CommandIdentityConflict'-and$history.MatchingReceiptRevision-eq$null) 'Out-of-range original fill conflict was hidden by current visibility.'
        $wire=CommandWire $fill;$wire.Id='qualification.fill.fresh.'+$revision;$wire.ExpectedRevision=$revision
        $fresh=New-QualificationCommand $wire
        $read=Probe $fresh 'assess-v1' 'Player';$write=Probe $fresh 'submit-v1' 'Player'
        Require (!$read.Admissible-and$read.MatchingReceiptRevision-eq$null-and$write.Legacy.Response-ceq'Unavailable' `
            -and$write.MatchingReceiptRevision-eq$null) 'Fresh out-of-range fill borrowed the original receipt.'
        $checks.Add('original-fill-conflicting-amount-and-fresh-unseen-rejection')
    }
    foreach($sale in @((State).HavenSales|Where-Object Status -EQ 'Paid')){
        $firstPaidCheckpoint=@($plan.checkpointRevisions|Where-Object{$_-ge$sale.UpdatedRevision}|Sort-Object|Select-Object -First 1)
        if($firstPaidCheckpoint.Count-eq0-or$revision-ne$firstPaidCheckpoint[0]){continue}
        $saleReceipt=@((State).Receipts|Where-Object{$_.Principal-ceq'TEST_ONLY.host'-and$_.Revision-eq$sale.StartRevision})
        Require ($saleReceipt.Count-eq1) 'Paid sale lost its exact original party receipt.'
        $originalSale=[Decennium.Foundation.CommandHistory]::Read($saleReceipt[0])
        Require ($originalSale.Kind-eq'StartHavenSale'-and$originalSale.Actor-ceq$sale.Basis.SellerId `
            -and$originalSale.Target-ceq$sale.Basis.OfferVersionId) 'Paid agreement does not bind the original StartHavenSale.'
        $goods=@((State).InventoryLots|Where-Object LotId -CEQ $sale.Basis.GoodsLotId)
        Require ($goods.Count-eq1-and$goods[0].OwnerId-ceq$sale.Basis.BuyerId) 'Expected real sale title transfer has not occurred.'
        $view=$session.View('Player');Unchanged
        Require (@($view.Items|Where-Object Id -CEQ $sale.Basis.GoodsLotId).Count-eq0) 'Buyer current stock was still published as Player inventory.'
        $checked=CheckOriginalReceipt $saleReceipt[0] 'original-sale-retry-after-paid-title-transfer'
        $payment=@($checked.history.Facts|Where-Object Key -CEQ 'sale.payment.copper')
        $quantity=@($checked.history.Facts|Where-Object Key -CEQ 'sale.goods.quantity')
        Require ($payment.Count-eq1-and$payment[0].Availability-ceq'Retained'-and$payment[0].Value.Integer-eq2 `
            -and$quantity.Count-eq1-and$quantity[0].Availability-ceq'Retained' `
            -and$quantity[0].Value.Quantity.Numerator-eq1-and$quantity[0].Value.Quantity.Denominator-eq1 `
            -and$quantity[0].Value.UnitId-ceq'mass-pound') 'Authorized original sale history lost its source-fixed two-copper/one-pound report.'
        $checks.Add('sale-report-retained-with-buyer-current-stock-hidden')
    }
    $session.SetSeatEnabled('Player',$false)
    try{
        $read=Probe $prior 'assess-v1' 'Player';$write=Probe $prior 'submit-v1' 'Player';$history=Probe $prior 'explain-v1' 'Player'
        Require ($read.Disposition-ceq'NotAuthorized'-and$write.Legacy.Response-ceq'NotAuthorized'-and$history.MatchingReceiptRevision-eq$null) 'Revoked authority disclosed or replayed a receipt.'
        $checks.Add('player-revocation-before-receipt-recognition')
    }finally{$session.SetSeatEnabled('Player',$true)}
    Unchanged
    $script:checkpointControls.Add(@{revision=$revision;checks=$checks.ToArray();canonicalUnchanged=$true;receiptProbe=if($receipt.Count){$receipt[0].Id}else{$null};originalReceiptControls=$originalReceiptChecks.ToArray()})
}
