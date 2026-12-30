Scriptname DCT_SetupQuestScript extends Quest
{Dracula's Castle - Transylvania Start: runs once, when the plugin first loads. DCT_CastleLever still calls MoveCastle
afterwards: a stopped quest keeps its script and its properties.}

ObjectReference Property CastleTransportMarker Auto
{Enable parent of the Solitude castle.}
ObjectReference Property SolitudeDoorbell Auto
ObjectReference Property InsideDoorSolitude Auto
ObjectReference Property InsideDoorTransylvania Auto
ObjectReference Property TowerDoorSolitude Auto
{Hidden behind the secret wall of the hall, which toggles it.}
ObjectReference Property TowerDoorTransylvania Auto
ObjectReference Property CountDoorSolitude Auto
ObjectReference Property CountDoorTransylvania Auto
Actor Property Leo Auto
Quest Property LeoQuest Auto
ObjectReference Property LeoStartMarker Auto

Event OnInit()
	RegisterForSingleUpdate(1.0)
EndEvent

Event OnUpdate()
	MoveCastle(False)
	MoveLeo()
	Stop()
EndEvent

; On the first load, the plugin already sets the Transylvania state: only a save where the original scripts recorded
; another one needs this. Everything else follows CastleTransportMarker, its enable parent.
Function MoveCastle(Bool abToSolitude)
	If abToSolitude
		ReplaceTowerDoor(TowerDoorTransylvania, TowerDoorSolitude)
		Replace(InsideDoorTransylvania, InsideDoorSolitude)
		Replace(CountDoorTransylvania, CountDoorSolitude)
		SolitudeDoorbell.Enable()
		CastleTransportMarker.Enable()
	Else
		ReplaceTowerDoor(TowerDoorSolitude, TowerDoorTransylvania)
		Replace(InsideDoorSolitude, InsideDoorTransylvania)
		Replace(CountDoorSolitude, CountDoorTransylvania)
		SolitudeDoorbell.Disable()
		CastleTransportMarker.Disable()
	EndIf
EndFunction

Function Replace(ObjectReference akGone, ObjectReference akShown)
	akGone.Disable()
	akShown.Enable()
EndFunction

; While the secret wall is closed, both doors stay hidden: opening it shows the right one.
Function ReplaceTowerDoor(ObjectReference akGone, ObjectReference akShown)
	If akGone.IsEnabled()
		Replace(akGone, akShown)
	EndIf
EndFunction

; From stage 5 on, Leo has met the player: his packages place him.
Function MoveLeo()
	If LeoQuest.GetStage() < 5 && !Leo.IsDead()
		Leo.MoveTo(LeoStartMarker)
		Leo.Enable()
	EndIf
EndFunction
