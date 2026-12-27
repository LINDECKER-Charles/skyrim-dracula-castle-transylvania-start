Scriptname DCT_TeleportEffectScript extends ActiveMagicEffect
{Dracula's Castle - Transylvania Start: on the teleport spell that the original mod gives after the Count's death. It only
led to the castle, so it was no way out of Transylvania.}

ObjectReference Property CastleMarker Auto
ObjectReference Property ShoreMarker Auto

Event OnEffectStart(Actor akTarget, Actor akCaster)
	Actor player = Game.GetPlayer()
	If akTarget != player
		Return
	EndIf

	If DCT_Travel.IsAtCastle(player)
		DCT_Travel.OpenPassage(player, ShoreMarker)
	Else
		DCT_Travel.OpenPassage(player, CastleMarker)
	EndIf
EndEvent
