Scriptname DCT_CastleLever extends ObjectReference
{Dracula's Castle - Transylvania Start: the lever of the entrance hall, there once the Count is dead. It sends the castle
to the shore of Solitude, and back to Transylvania.}

GlobalVariable Property LeverEnabled Auto
{DCT_LeverEnabled. 0: the castle cannot leave Transylvania. If it is at Solitude, it can still come back.}
Quest Property SetupQuest Auto
{DCT_SetupQuest: holds the doors to switch.}
ObjectReference Property SolitudeFrontDoor Auto
{Locked until someone pulls the chain next to it. Here the player came in through Transylvania: nobody did.}
ObjectReference Property ReturnMarker Auto
{Where the power of the tome takes the player back.}
ObjectReference Property ShoreMarker Auto
ObjectReference Property SolitudeFrontMarker Auto
Sound Property MoveSound Auto
Message Property ToSolitudeMessage Auto
Message Property ToTransylvaniaMessage Auto
Message Property LeverOffMessage Auto

Event OnActivate(ObjectReference akActionRef)
	If akActionRef != Game.GetPlayer()
		Return
	EndIf
	GoToState("Moving")
	If DCT_Travel.IsCastleAtSolitude()
		MoveCastle(False, ShoreMarker, ToTransylvaniaMessage)
	ElseIf LeverEnabled.GetValue() != 0.0
		SolitudeFrontDoor.Lock(False, True)
		MoveCastle(True, SolitudeFrontMarker, ToSolitudeMessage)
	Else
		LeverOffMessage.Show()
	EndIf
	GoToState("")
EndEvent

Function MoveCastle(Bool abToSolitude, ObjectReference akSafePlace, Message akMessage)
	MoveSound.Play(Self)
	(SetupQuest as DCT_SetupQuestScript).MoveCastle(abToSolitude)
	If IsOnCastleSite(ReturnMarker)
		ReturnMarker.MoveTo(akSafePlace)
	EndIf
	akMessage.Show()
EndFunction

; Where the castle stands at Solitude. A place on the shore ends up under it, and a place on its walls in mid-air once it
; is gone.
Bool Function IsOnCastleSite(ObjectReference akPlace)
	Float x = akPlace.GetPositionX()
	Float y = akPlace.GetPositionY()
	Return akPlace.GetWorldSpace() == ShoreMarker.GetWorldSpace() && x >= -65000.0 && x <= -50000.0 && y >= 83000.0 && y <= 99000.0
EndFunction

; One move at a time.
State Moving
	Event OnActivate(ObjectReference akActionRef)
	EndEvent
EndState
