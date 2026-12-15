namespace Snowship.NEntity
{
	// Opens while someone passes through (EntityDoorService). An open door draws its open sheet and lets light through.
	// Nothing is saved: a loaded door starts closed and opens again if someone is in it.
	public class DoorComponent : IComponent
	{
		// Same layout as the closed sheet (one sprite per rotation); null draws the closed sheet
		public string OpenSpritePath { get; }

		public bool IsOpen { get; private set; }

		public DoorComponent(string openSpritePath)
		{
			OpenSpritePath = string.IsNullOrEmpty(openSpritePath) ? null : openSpritePath;
		}

		// True if it changed
		internal bool SetOpen(bool open)
		{
			if (IsOpen == open) {
				return false;
			}
			IsOpen = open;
			return true;
		}
	}
}
