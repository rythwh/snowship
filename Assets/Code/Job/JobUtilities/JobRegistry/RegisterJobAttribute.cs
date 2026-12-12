using System;

namespace Snowship.NJob
{
	[AttributeUsage(AttributeTargets.Class, Inherited = false)]
	public class RegisterJobAttribute : Attribute
	{
		public string Group { get; }
		public string SubGroup { get; }
		public string JobName { get; }
		// The job whose icon this one uses (ui_icon_job_<IconName>); its own name if unset
		public string IconName { get; set; }

		public RegisterJobAttribute(string group, string subGroup, string jobName) {
			Group = group;
			SubGroup = subGroup;
			JobName = jobName;
		}
	}
}