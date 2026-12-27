Scriptname DCT_PassageEffectScript extends ActiveMagicEffect
{Dracula's Castle - Transylvania Start: travels to the castle or, from there, back to where the player came from.}

ObjectReference Property CastleMarker Auto
ObjectReference Property ReturnMarker Auto
{Dropped where the player leaves from. Still in Transylvania: never used.}
ObjectReference Property FallbackMarker Auto
{Way back for a player who did not come with this power.}
Message Property CombatMessage Auto

Event OnEffectStart(Actor akTarget, Actor akCaster)
	Actor player = Game.GetPlayer()
	If akTarget != player
		Return
	EndIf
	If player.IsInCombat()
		CombatMessage.Show()
		Return
	EndIf

	ObjectReference destination = CastleMarker
	If !DCT_Travel.IsAtCastle(player)
		ReturnMarker.MoveTo(player)
	ElseIf ReturnMarker.GetWorldSpace() == DCT_Travel.GetTransylvania()
		destination = FallbackMarker
	Else
		destination = ReturnMarker
	EndIf
	DCT_Travel.OpenPassage(player, destination)
EndEvent
