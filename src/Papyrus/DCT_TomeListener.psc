Scriptname DCT_TomeListener extends ReferenceAlias
{Watch only the player's copy of the passage tome. Crafting and looting both add it to inventory.}

Book Property Tome Auto
Spell Property Passage Auto
Quest Property Story Auto
Bool handling = False

Event OnInit()
    AddInventoryEventFilter(Tome)
    RegisterForSingleUpdate(1.0)
EndEvent

Event OnPlayerLoadGame()
    RegisterForSingleUpdate(1.0)
EndEvent

Event OnUpdate()
    ; Upgrading with an unread tome or a power learned before this objective existed.
    Actor player = Game.GetPlayer()
    If player.GetItemCount(Tome) > 0 || player.HasSpell(Passage)
        BeginJourney()
    ElseIf Story.GetStage() >= 5 || Story.IsCompleted()
        GetOwningQuest().Stop()
    EndIf
EndEvent

Event OnItemAdded(Form akBaseItem, Int aiItemCount, ObjectReference akItemReference, ObjectReference akSourceContainer)
    If akBaseItem == Tome
        BeginJourney()
    EndIf
EndEvent

Function BeginJourney()
    ; A save-load check and an inventory event can overlap while SetStage waits.
    If handling
        Return
    EndIf
    handling = True
    If Story.GetStage() < 1 && !Story.IsCompleted()
        Story.SetStage(1)
    EndIf
    If Story.GetStage() == 1 && !Story.IsCompleted() && !Story.IsObjectiveCompleted(1) && !Story.IsObjectiveDisplayed(1)
        Story.SetObjectiveDisplayed(1)
    EndIf
    If Story.GetStage() >= 1 || Story.IsCompleted()
        GetOwningQuest().Stop()
    Else
        handling = False
    EndIf
EndFunction
