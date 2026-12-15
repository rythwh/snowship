using System.Runtime.CompilerServices;

// EditMode tests drive state changes that only the game's services make (e.g. PlantComponent.Grow)
[assembly: InternalsVisibleTo("Snowship.Tests.EditMode")]
