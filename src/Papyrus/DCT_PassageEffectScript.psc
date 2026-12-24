Scriptname DCT_PassageEffectScript extends ActiveMagicEffect
{Dracula's Castle - Transylvania Start: travels to the castle or, from there, back to where the player came from.}

WorldSpace Property Transylvania Auto
Location Property CastleLocation Auto
{Set on every interior of the castle.}
ObjectReference Property CastleMarker Auto
ObjectReference Property ReturnMarker Auto
{Dropped where the player leaves from. Still in Transylvania: never used.}
ObjectReference Property FallbackMarker Auto
{Way back for a player who did not come with this power.}
Message Property CombatMessage Auto
Sound Property PortalSound Auto
VisualEffect Property TeleportOutEffect Auto
VisualEffect Property TeleportInEffect Auto
Idle Property TeleportIdle Auto

Event OnEffectStart(Actor akTarget, Actor akCaster)
	Actor player = Game.GetPlayer()
	If akTarget != player
		Return
	EndIf
	If player.IsInCombat()
		CombatMessage.Show()
		Return
	EndIf

	Bool leaving = IsAtCastle(player)
	ObjectReference destination = CastleMarker
	If !leaving
		ReturnMarker.MoveTo(player)
	ElseIf ReturnMarker.GetWorldSpace() == Transylvania
		destination = FallbackMarker
	Else
		destination = ReturnMarker
	EndIf

	Game.ForceThirdPerson()
	player.PlayIdle(TeleportIdle)
	PortalSound.Play(player)
	TeleportOutEffect.Play(player, 3)
	Utility.Wait(2.5)
	Travel(player, destination, leaving)
	TeleportInEffect.Play(player, 2)
EndEvent

; Fast travel brings the followers. MoveTo covers the places where the game refuses it: it is forbidden in Transylvania.
Function Travel(Actor akPlayer, ObjectReference akDestination, Bool abLeaving)
	Game.FadeOutGame(false, true, 0.5, 0.5)
	Game.EnableFastTravel()
	Game.FastTravel(akDestination)
	Utility.Wait(1.0)
	If IsAtCastle(akPlayer) == abLeaving
		akPlayer.MoveTo(akDestination)
	EndIf
EndFunction

Bool Function IsAtCastle(Actor akPlayer)
	Return akPlayer.GetWorldSpace() == Transylvania || akPlayer.GetCurrentLocation() == CastleLocation
EndFunction
