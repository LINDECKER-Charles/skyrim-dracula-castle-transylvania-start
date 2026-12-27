Scriptname DCT_ReturnStoneScript extends ObjectReference
{Dracula's Castle - Transylvania Start: the stone in front of the castle, a way back to Skyrim that needs no spell.}

ObjectReference Property ShoreMarker Auto

Event OnActivate(ObjectReference akActionRef)
	Actor player = Game.GetPlayer()
	If akActionRef == player
		GoToState("Travelling")
		DCT_Travel.OpenPassage(player, ShoreMarker)
		GoToState("")
	EndIf
EndEvent

; One trip at a time.
State Travelling
	Event OnActivate(ObjectReference akActionRef)
	EndEvent
EndState
