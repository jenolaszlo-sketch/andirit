# Colon syntax
inventory := module:
    Capacity<public>:int = 20

    slot<public> := class:
        Item<public>:string = ""

# Bracket syntax (also supported)
crafting := module { Recipes<public>:int = 8 }
