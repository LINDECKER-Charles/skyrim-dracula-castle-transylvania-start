Scriptname DCT_TeleportEffectScript extends ActiveMagicEffect
{Dracula's Castle - Transylvania Start: on the teleport spell that the original mod gives after the Count's death. It only
led to the castle, so it was no way out of Transylvania.}

ObjectReference Property CastleMarker Auto
ObjectReference Property ShoreMarker Auto
ObjectReference Property SolitudeCastleMarker Auto
{Where the original mod leads while the castle is at Solitude.}
ObjectReference Property SolitudeFrontMarker Auto
{Way out while the castle is at Solitude: ShoreMarker is then under it.}

Event OnEffectStart(Actor akTarget, Actor akCaster)
	Actor player = Game.GetPlayer()
	If akTarget != player
		Return
	EndIf

	ObjectReference entrance = CastleMarker
	ObjectReference wayOut = ShoreMarker
	If DCT_Travel.IsCastleAtSolitude()
		entrance = SolitudeCastleMarker
		wayOut = SolitudeFrontMarker
	EndIf

	If DCT_Travel.IsAtCastle(player)
		DCT_Travel.OpenPassage(player, wayOut)
	Else
		DCT_Travel.OpenPassage(player, entrance)
	EndIf
EndEvent
