Scriptname DCT_CastleEnemy extends Actor
{Dracula's Castle - Transylvania Start: on every outside enemy of the castle. When its cell resets, the game can switch
one back on although its enable parent keeps it off: it leaves again as soon as it shows up.}

ObjectReference Property GoneWhenEnabled Auto
{HO20_CountDeathMarker, enabled by the death of the Count. None: only the other marker counts.}
ObjectReference Property GoneWhenDisabled Auto
{HO20_CastleTransportMarker01, disabled while the castle is in Transylvania. Set on the enemies of Solitude only: the
castle goes back there once the Count is dead, without them. None: only the other marker counts.}
ObjectReference Property Exile Auto
{DCT_EnemyExileMarker, in a cell that nobody visits. The game refuses to disable a reference that has an enable parent.}

Event OnInit()
	LeaveIfGone()
EndEvent

Event OnCellAttach()
	LeaveIfGone()
EndEvent

Event OnLoad()
	LeaveIfGone()
EndEvent

Function LeaveIfGone()
	If Exile && IsGone() && IsEnabled()
		StopCombat()
		MoveTo(Exile)
	EndIf
EndFunction

Bool Function IsGone()
	Return (GoneWhenEnabled && GoneWhenEnabled.IsEnabled()) || (GoneWhenDisabled && (GoneWhenDisabled.IsDisabled() || IsCountDead()))
EndFunction

; HO20_CountDeathMarker. No property: saves already hold this script on the enemies of Solitude.
Bool Function IsCountDead()
	Return (Game.GetFormFromFile(0x00299D46, "DraculasCastle.esp") as ObjectReference).IsEnabled()
EndFunction
