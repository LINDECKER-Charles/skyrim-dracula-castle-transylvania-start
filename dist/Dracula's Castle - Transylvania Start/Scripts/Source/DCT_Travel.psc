Scriptname DCT_Travel Hidden
{Dracula's Castle - Transylvania Start: the trip between Skyrim and the castle, the same for the power, the teleport
spell of the original mod and the stone in front of the castle.}

; HO20_CastleTransportMarker01: the lever of the castle can send it back to the shore of Solitude.
Bool Function IsCastleAtSolitude() Global
	Return (Game.GetFormFromFile(0x004FE88B, "DraculasCastle.esp") as ObjectReference).IsEnabled()
EndFunction

; In Transylvania, or in any interior of the castle.
Bool Function IsAtCastle(Actor akPlayer) Global
	Return akPlayer.GetWorldSpace() == GetTransylvania() || akPlayer.GetCurrentLocation() == GetCastle()
EndFunction

Function OpenPassage(Actor akPlayer, ObjectReference akDestination) Global
	Sound portalSound = Game.GetFormFromFile(0x0004E793, "Skyrim.esm") as Sound
	VisualEffect outEffect = Game.GetFormFromFile(0x00102731, "Skyrim.esm") as VisualEffect
	VisualEffect inEffect = Game.GetFormFromFile(0x00102730, "Skyrim.esm") as VisualEffect
	Idle portalIdle = Game.GetFormFromFile(0x0007DDAB, "Skyrim.esm") as Idle

	Game.ForceThirdPerson()
	akPlayer.PlayIdle(portalIdle)
	portalSound.Play(akPlayer)
	outEffect.Play(akPlayer, 3)
	Utility.Wait(2.5)
	Travel(akPlayer, akDestination)
	inEffect.Play(akPlayer, 2)
EndFunction

; Fast travel brings the followers. MoveTo covers the places where the game refuses it: it is forbidden in Transylvania.
Function Travel(Actor akPlayer, ObjectReference akDestination) Global
	Bool leaving = IsAtCastle(akPlayer)
	Game.FadeOutGame(false, true, 0.5, 0.5)
	Game.EnableFastTravel()
	Game.FastTravel(akDestination)
	Utility.Wait(1.0)
	If IsAtCastle(akPlayer) == leaving && !IsBeside(akPlayer, akDestination)
		akPlayer.MoveTo(akDestination)
	EndIf
EndFunction

; The outside of the castle at Solitude is no part of the castle for IsAtCastle. The distance alone means nothing between
; two worldspaces.
Bool Function IsBeside(Actor akPlayer, ObjectReference akDestination) Global
	Return akPlayer.GetWorldSpace() == akDestination.GetWorldSpace() && akPlayer.GetDistance(akDestination) < 1024.0
EndFunction

WorldSpace Function GetTransylvania() Global
	Return Game.GetFormFromFile(0x004B1A2E, "DraculasCastle.esp") as WorldSpace
EndFunction

; Set on every interior of the castle.
Location Function GetCastle() Global
	Return Game.GetFormFromFile(0x00229E13, "DraculasCastle.esp") as Location
EndFunction
