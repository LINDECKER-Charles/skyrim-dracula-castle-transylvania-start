Scriptname DCT_Menu extends SKI_ConfigBase
{Dracula's Castle - Transylvania Start: page of the add-on in the menu of SkyUI, on DCT_MenuQuest. Without SkyUI this
script does not load, so no other script may name it: the global can be set from the console instead.}

GlobalVariable Property LeverEnabled Auto
{DCT_LeverEnabled.}

Event OnConfigInit()
	ModName = "Transylvania Start"
EndEvent

Event OnPageReset(String asPage)
	SetCursorFillMode(TOP_TO_BOTTOM)
	AddToggleOptionST("CastleLever", "Castle lever", LeverEnabled.GetValue() != 0.0)
EndEvent

Function SetLeverEnabled(Bool abEnabled)
	LeverEnabled.SetValue(abEnabled as Float)
	SetToggleOptionValueST(abEnabled)
EndFunction

State CastleLever
	Event OnSelectST()
		SetLeverEnabled(LeverEnabled.GetValue() == 0.0)
	EndEvent

	Event OnDefaultST()
		SetLeverEnabled(True)
	EndEvent

	Event OnHighlightST()
		SetInfoText("On (default): once the Count is dead, the lever in the entrance hall sends the castle to the shore of Solitude. Pull it again to bring the castle back.\nOff: the castle cannot leave Transylvania. If it is at Solitude, the lever still brings it back.")
	EndEvent
EndState
