Scriptname DCT_LeoScript extends Actor
{Dracula's Castle - Transylvania Start: takes Leo through the trips he cannot walk. No path leads to or from Transylvania.}

Quest Property LeoQuest Auto
Package Property RefusePackage Auto
{Sends Leo to the Winking Skeever when the player turns him down.}
ObjectReference Property InnMarker Auto
WorldSpace Property Transylvania Auto
Sound Property PortalSound Auto
VisualEffect Property TeleportOutEffect Auto

Event OnPackageStart(Package akNewPackage)
	If akNewPackage == RefusePackage && GetWorldSpace() == Transylvania
		PortalSound.Play(Self)
		TeleportOutEffect.Play(Self, 3)
		Utility.Wait(2.0)
		MoveTo(InnMarker)
	EndIf
EndEvent

Event OnCellDetach()
	RegisterForSingleUpdate(2.0)
EndEvent

Event OnUpdate()
	Actor player = Game.GetPlayer()
	If IsOnQuestWithPlayer() && !Is3DLoaded() && GetParentCell() != player.GetParentCell()
		MoveTo(player)
	EndIf
EndEvent

; Stages during which Leo's quest package follows the player, unless told to wait.
Bool Function IsOnQuestWithPlayer()
	Int stage = LeoQuest.GetStage()
	Return stage >= 10 && stage < 60 && GetActorValue("WaitingForPlayer") == 0.0
EndFunction
