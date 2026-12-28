Scriptname DCT_MeetLeo extends Quest Hidden
{Quest stage fragments for Leo's two replies. A visit without the tome need not have displayed the objective.}

Function Fragment_5()
    FinishIntroduction()
EndFunction

Function Fragment_10()
    FinishIntroduction()
EndFunction

Function FinishIntroduction()
    If IsObjectiveDisplayed(1) && !IsObjectiveCompleted(1)
        SetObjectiveCompleted(1)
    EndIf
EndFunction
