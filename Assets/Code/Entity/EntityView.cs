using Snowship.NUtilities;
using UnityEngine;

namespace Snowship.NEntity
{
	public class EntityView : MonoBehaviour
	{
		private const float BlueprintAlpha = 0.5f;

		private Entity entity;
		private SpriteRenderer spriteRenderer;

		public void Initialize(Entity entity)
		{
			this.entity = entity;
			spriteRenderer = GetComponent<SpriteRenderer>();
			if (spriteRenderer == null) {
				spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
			}
			spriteRenderer.sortingOrder = (int)SortingOrder.Object;

			entity.OnComponentsChanged += OnComponentsChanged;
			UpdateView();
		}

		private void OnComponentsChanged(Entity _)
		{
			UpdateView();
		}

		public void UpdateView()
		{
			if (entity == null) return;

			Vector3 pivotOffset = Vector3.zero;
			if (entity.TryGet(out RenderingComponent rendering)) {
				spriteRenderer.sprite = EntitySpriteLoader.Load(rendering.SpritePath);

				if (spriteRenderer.sprite != null) {
					float pixelsPerUnit = spriteRenderer.sprite.pixelsPerUnit;
					float height = spriteRenderer.sprite.rect.height / pixelsPerUnit;
					float width = spriteRenderer.sprite.rect.width / pixelsPerUnit;

					Vector2 actualPivot = spriteRenderer.sprite.pivot / spriteRenderer.sprite.rect.size;

					float offsetX = (rendering.PivotX - actualPivot.x) * width;
					float offsetY = (rendering.PivotY - actualPivot.y) * height;

					pivotOffset = new Vector3(-offsetX, -offsetY, 0);
				}
			}

			if (entity.TryGet(out WorldLocationComponent location)) {
				transform.position = new Vector3(location.Tile.PositionGrid.x + 0.5f, location.Tile.PositionGrid.y + 0.5f, 0) + pivotOffset;
				// TODO: handle rotation if needed
			}

			bool isBlueprint = entity.TryGet(out BlueprintMarkerComponent _);
			spriteRenderer.color = new Color(1f, 1f, 1f, isBlueprint ? BlueprintAlpha : 1f);
		}

		private void OnDestroy()
		{
			if (entity != null) {
				entity.OnComponentsChanged -= OnComponentsChanged;
			}
		}
	}
}
