Utilities := module:
    # Constants with explicit types
    Version<public>:int = 1
    AppName<public>:string = "MyApp"

    # Functions
    Calculate<public>(X:int)<computes>:int = X * 2

    # Classes, interfaces, structs
    data_class<public> := class:
        Value<public>:int

    data_interface<public> := interface:
        GetValue<public>()<computes>:int

    data_struct<public> := struct:
        X:float
        Y:float

    # Enums
    status<public> := enum:
        Active
        Inactive

    # Nested modules
    Nested<public> := module:
        Label<public>:string = "nested"

    # Type aliases
    coordinate<public> := tuple(float, float)

    # Refinement types
    positive_int<public> := type{X:int where X > 0}
