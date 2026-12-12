using VContainer;
using VContainer.Unity;

namespace Snowship.NResource
{
	public static class ResourceServiceInstaller
	{
		public static void Install(IContainerBuilder builder) {
			builder.Register<ResourceProvider>(Lifetime.Singleton).AsSelf().AsImplementedInterfaces();
			builder.Register<WorldObjectQuery>(Lifetime.Singleton).AsImplementedInterfaces();
			builder.RegisterEntryPoint<ResourceLoader>(Lifetime.Singleton).AsSelf();
			builder.RegisterEntryPoint<ResourceManager>(Lifetime.Singleton).AsSelf();
		}
	}
}
