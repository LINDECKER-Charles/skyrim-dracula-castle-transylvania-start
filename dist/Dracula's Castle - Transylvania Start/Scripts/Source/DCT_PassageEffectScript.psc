Scriptname DCT_PassageEffectScript extends ActiveMagicEffect
{Dracula's Castle - Transylvania Start: travels to the castle or, from there, back to where the player came from.}

ObjectReference Property CastleMarker Auto
ObjectReference Property ReturnMarker Auto
{Dropped where the player leaves from. Still in Transylvania: never used.}
ObjectReference Property FallbackMarker Auto
{Way back for a player who did not come with this power.}
ObjectReference Property SolitudeFrontMarker Auto
{Way in, and way back, while the castle is at Solitude: FallbackMarker is then under it.}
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

	ObjectReference entrance = CastleMarker
	ObjectReference fallback = FallbackMarker
	If DCT_Travel.IsCastleAtSolitude()
		entrance = SolitudeFrontMarker
		fallback = SolitudeFrontMarker
	EndIf

	ObjectReference destination = entrance
	If !DCT_Travel.IsAtCastle(player)
		ReturnMarker.MoveTo(player)
	ElseIf ReturnMarker.GetWorldSpace() == DCT_Travel.GetTransylvania()
		destination = fallback
	Else
		destination = ReturnMarker
	EndIf
	DCT_Travel.OpenPassage(player, destination)
EndEvent
