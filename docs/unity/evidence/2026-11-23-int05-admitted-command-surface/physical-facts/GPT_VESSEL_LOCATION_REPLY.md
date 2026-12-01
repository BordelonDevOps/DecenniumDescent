Confirmed: at ca3157c71, I found no existing authorization to disclose TestOnlyCropPolicy.PlotId through these two vessel-history fields. Those endpoints remain independently Withheld.

The inspected sources support that interpretation:

KnownTarget admits the selected Flask for HandleVessel. Native Pickup/Drop eligibility and AtPlot checks do not establish a public-location disclosure permission. Neither ProjectItems nor the inspected service/work-control target rules supplies that missing grant.
N_VESSEL_LOCATION_HISTORY expressly requires independent current authorization for each nonactor location.
FIELD_POLICY05, correction 1 preserves that conjunction; owning the history does not authorize its location endpoints.

For the stated native history, with the other required predicates satisfied:

Operation	locationBeforeId	locationAfterId
Pickup from Plot	Withheld	Authorized own-actor identity
Drop onto Plot	Authorized own-actor identity	Withheld

Keep both registered keys. The withheld endpoint carries no protected value or causes; it is not NotApplicable or NotRetained. Separately authorized current vessel, receipt/history and own-actor facts remain available. Vessel permission supplies no additional contents grant.

This conclusion follows actual inspection of the pinned contract and source. I have not inspected or tested your uncommitted physical implementation. Coordination remains here; final INT-05 qualification and acceptance remain open.
