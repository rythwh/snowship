using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Cysharp.Threading.Tasks;
using JetBrains.Annotations;
using Snowship.NResource;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using VContainer.Unity;

namespace Snowship.NJob
{
	[UsedImplicitly]
	public class JobRegistry : IStartable
	{
		private readonly IResourceQuery resourceQuery;

		private readonly List<JobGroup> jobGroups = new();
		private readonly Dictionary<Type, object> jobDefinitionTypeToDefinitionMap = new();
		private readonly Dictionary<string, object> jobNameToDefinitionMap = new();

		public JobRegistry(IResourceQuery resourceQuery) {
			this.resourceQuery = resourceQuery;
		}

		public void Start() {
			CreateJobRegistry();
		}

		internal void CreateJobRegistry() {
			List<Type> jobTypes = Assembly
				.GetExecutingAssembly()
				.GetTypes()
				.Where(type => type.GetCustomAttributes(typeof(RegisterJobAttribute), false).Any())
				.ToList();

			foreach (Type jobType in jobTypes) {

				RegisterJobAttribute attribute = (RegisterJobAttribute)jobType
					.GetCustomAttributes(typeof(RegisterJobAttribute), false)
					.First();

				JobGroup jobGroup = jobGroups.Find(g => g.Name == attribute.Group);
				if (jobGroup == null) {
					jobGroup = new JobGroup(attribute.Group, null);
					jobGroups.Add(jobGroup);
				}

				if (jobGroup.Children.Find(g => g.Name == attribute.SubGroup) is not JobGroup jobSubGroup) {
					jobSubGroup = new JobGroup(attribute.SubGroup, null);
					jobGroup.Children.Add(jobSubGroup);
				}

				string jobName = attribute.JobName;

				CreateJobDefinition(jobType, jobGroup, jobSubGroup, jobName, attribute.IconName ?? jobName);
			}
		}

		private void CreateJobDefinition(Type jobType, JobGroup jobGroup, JobGroup jobSubGroup, string jobName, string iconName) {
			IJobDefinition jobDefinition = Activator.CreateInstance(jobType, jobGroup, jobSubGroup, jobName) as IJobDefinition
				?? throw new InvalidOperationException();

			jobSubGroup.Children.Add(jobDefinition);
			jobDefinitionTypeToDefinitionMap.Add(jobDefinition.GetType(), jobDefinition);
			jobNameToDefinitionMap.Add(jobName, jobDefinition);

			jobDefinition.SetIcon(LoadIcon(iconName)).Forget();
		}

		public IJobDefinition GetJobDefinition<TJob, TJobDefinition>() where TJobDefinition : class, IJobDefinition {
			return jobDefinitionTypeToDefinitionMap.GetValueOrDefault(typeof(TJobDefinition)) as IJobDefinition;
		}

		public IJobDefinition GetJobDefinition(Type jobDefinitionType) {
			return jobDefinitionTypeToDefinitionMap.GetValueOrDefault(jobDefinitionType) as IJobDefinition;
		}

		public IJobDefinition GetJobTypeFromName(string jobName) {
			return jobNameToDefinitionMap[jobName] as IJobDefinition;
		}

		public JobGroup GetJobGroup(string groupToFind) {
			return jobGroups.FirstOrDefault(group => group.Name == groupToFind);
		}

		private async UniTask<Sprite> LoadIcon(string jobName) {
			string key = $"ui_icon_job_{jobName}";

			// A missing icon shouldn't surface as an InvalidKeyException; the job still works without one
			AsyncOperationHandle<IList<IResourceLocation>> locationsHandle = Addressables.LoadResourceLocationsAsync(key, typeof(Sprite));
			IList<IResourceLocation> locations = await locationsHandle;
			bool iconExists = locations is { Count: > 0 };
			Addressables.Release(locationsHandle);
			if (!iconExists) {
				Debug.LogWarning($"No job icon found in Addressables with key {key}");
				return null;
			}

			AsyncOperationHandle<Sprite> jobIconOperationHandle = Addressables.LoadAssetAsync<Sprite>(key);
			jobIconOperationHandle.ReleaseHandleOnCompletion();
			return await jobIconOperationHandle;
		}
	}
}
