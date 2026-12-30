using System.Reflection;
using Elements;
using Elements.Battle;
using Spine;
using UnityEngine;

static class SpineTrackCheck
{
    public static void Run()
    {
        var battle = new BattleManager { skipping = true };
        var ctrl = new GameObject().AddComponent<BattleSpineController>();
        var field = typeof(BattleSpineController).GetField("staticBattleManager",
            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)!;
        var previous = field.GetValue(ctrl);
        try
        {
            field.SetValue(ctrl, battle);
            ctrl.enabled = ctrl.valid = true;
            ctrl.gameObject.SetActive(true);
            var data = new SkeletonData();
            var bone = new BoneData(0, "root", null);
            data.Bones.Add(bone);
            data.Slots.Add(new SlotData(0, "slot", bone));
            ctrl.skeleton = new Skeleton(data);
            ctrl.state = new AnimationState(new AnimationStateData(data));
            var attachment = new AttachmentTimeline(1, 0);
            attachment.SetFrame(0, 0f, null);
            var timelines = new ExposedList<Timeline>();
            timelines.Add(attachment);
            var clip = new Spine.Animation("probe", timelines, 0.05f);
            var slot = ctrl.skeleton.Slots.Items[0];
            slot.Attachment = new RegionAttachment("visible");
            var entry = ctrl.state.SetAnimation(0, clip, false);
            var next = ctrl.state.AddAnimation(0, clip, false, 0.05f);
            var callbacks = new List<string>();
            entry.Complete += _ => callbacks.Add("entry");
            ctrl.state.Complete += _ => callbacks.Add("state");
            ctrl.RealUpdate(true);
            ctrl.RealUpdate(true);
            if (callbacks.Count != 0) throw new Exception("early Spine completion");
            ctrl.RealUpdate(true);
            if (slot.Attachment == null || !callbacks.SequenceEqual(new[] { "entry", "state" }) ||
                ctrl.state.GetCurrent(0) != entry || ctrl.skeleton.Time != entry.TrackTime)
                throw new Exception("skipped track lost its clock, completion order or attachment");
            battle.skipping = false;
            ctrl.RealUpdate(true);
            if (ctrl.state.GetCurrent(0) != next || callbacks.Count != 2 || slot.Attachment != null)
                throw new Exception("visible track failed to advance or apply its attachment");
            ctrl.state.ClearTracks();
            if (ctrl.state.LightApply(ctrl.skeleton, false)) throw new Exception("empty track marked applied");
        }
        finally { field.SetValue(ctrl, previous); }
    }
}
