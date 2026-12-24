Scriptname DCT_SetupQuestScript extends Quest
{Dracula's Castle - Transylvania Start: runs once, when the plugin first loads.}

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
	MoveCastle()
	MoveLeo()
	Stop()
EndEvent

; The plugin already sets this state. Only a save where the original scripts recorded another one needs it.
Function MoveCastle()
	If TowerDoorSolitude.IsEnabled()
		TowerDoorTransylvania.Enable()
		TowerDoorSolitude.Disable()
	EndIf
	InsideDoorSolitude.Disable()
	InsideDoorTransylvania.Enable()
	CountDoorSolitude.Disable()
	CountDoorTransylvania.Enable()
	SolitudeDoorbell.Disable()
	CastleTransportMarker.Disable()
EndFunction

; From stage 5 on, Leo has met the player: his packages place him.
Function MoveLeo()
	If LeoQuest.GetStage() < 5 && !Leo.IsDead()
		Leo.MoveTo(LeoStartMarker)
		Leo.Enable()
	EndIf
EndFunction
