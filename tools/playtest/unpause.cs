// Quick Start begins paused. This unpauses and steps the speed up 3 times (call ChangeTimeModifier(-1) to slow down).
var tm = Snowship.GameManager.Get<Snowship.NTime.TimeManager>();
var m = typeof(Snowship.NTime.TimeManager).GetMethod("ChangeTimeModifier", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
m.Invoke(tm, new object[] { 1 }); m.Invoke(tm, new object[] { 1 }); m.Invoke(tm, new object[] { 1 });
return "paused=" + tm.Time.Paused + " mod=" + tm.Time.TimeModifier;
