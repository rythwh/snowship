using Snowship.NMaterial;
using VContainer;
using VContainer.Unity;

namespace Snowship.NEntity
{
	public static class EntityServiceInstaller
	{
		public static void Install(IContainerBuilder builder)
		{
			builder.RegisterEntryPoint<EntityRegistry>(Lifetime.Singleton).AsSelf();
			builder.Register<EntityProvider>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
			builder.Register<LocationService>(Lifetime.Singleton).AsSelf();
			builder.Register<StatService>(Lifetime.Singleton).AsSelf();
			builder.Register<CostService>(Lifetime.Singleton).AsSelf();

			// builder.RegisterInstance(...MaterialRegistry...).AsSelf();

			builder.Register<IJsonComponentFactory, BaseStatsFactory>(Lifetime.Singleton);
			builder.Register<IJsonComponentFactory, BaseRecipeFactory>(Lifetime.Singleton);
			builder.Register<IJsonComponentFactory, MaterialOptionsFactory>(Lifetime.Singleton);
			builder.Register<IJsonComponentFactory, QualityFactory>(Lifetime.Singleton);
			builder.Register<IJsonComponentFactory, ContainerFactory>(Lifetime.Singleton);
			builder.Register<IJsonComponentFactory, BedFactory>(Lifetime.Singleton);
			builder.Register<IJsonComponentFactory, CraftingFactory>(Lifetime.Singleton);
			builder.Register<IJsonComponentFactory, PlantFactory>(Lifetime.Singleton);
			builder.Register<IJsonComponentFactory, BuildingFactory>(Lifetime.Singleton);
			builder.Register<IJsonComponentFactory, RenderingFactory>(Lifetime.Singleton);
			builder.Register<IJsonComponentFactory, LightFactory>(Lifetime.Singleton);
			builder.Register<IJsonComponentFactory, DoorFactory>(Lifetime.Singleton);
			builder.Register<IJsonComponentFactory, TradingPostFactory>(Lifetime.Singleton);

			builder.Register<JsonComponentFactoryRegistry>(Lifetime.Singleton).AsSelf();

			builder.Register<JsonEntityLoader>(Lifetime.Singleton).AsSelf();
			builder.Register<JsonEntityService>(Lifetime.Singleton).AsSelf();
			builder.Register(resolver => resolver.Resolve<JsonEntityService>().Registry, Lifetime.Singleton).AsSelf();
			builder.Register<BlueprintBuilder>(Lifetime.Singleton).AsSelf();
			builder.Register<EntityCostBridge>(Lifetime.Singleton).AsSelf();
			builder.Register<EntityTileService>(Lifetime.Singleton).AsSelf();
			builder.RegisterEntryPoint<EntityLightService>(Lifetime.Singleton);
			builder.RegisterEntryPoint<EntityDoorService>(Lifetime.Singleton);
			builder.RegisterEntryPoint<EntityCraftingService>(Lifetime.Singleton).AsSelf();
			builder.RegisterEntryPoint<EntityFarmService>(Lifetime.Singleton).AsSelf();
			builder.RegisterEntryPoint<EntityTeardownService>(Lifetime.Singleton);
			builder.Register<EntitySaveService>(Lifetime.Singleton).AsSelf();

			builder.RegisterComponentOnNewGameObject<EntityViewManager>(Lifetime.Singleton, "EntityViewManager");
			// Nothing depends on EntityViewManager, so resolve it eagerly or its GameObject is never created
			builder.RegisterBuildCallback(resolver => resolver.Resolve<EntityViewManager>());

			// builder.RegisterInstance(...ObjectDefRegistry...).AsSelf();
		}
	}
}
