using System.Collections;
using System.Collections.Generic;
using RosMessageTypes.Geometry;
using Unity.Robotics.ROSTCPConnector.ROSGeometry;
using UnityEngine;

namespace PWRISimulator.ROS
{
    /// <summary>
    /// ブルドーザのglobal_pose
    /// グローバル座標系における車両の中心位置および速度
    /// </summary>
    public class BulldozerGlobalPosePublisher : OdometryPublisher
    {
        [SerializeField] BulldozerJoints bulldozerJoint;
        [SerializeField] uint frequency = 60;
        private double previousTime = 0;
        protected override void DoUpdate()
        {
            double time = Time.fixedTimeAsDouble;
            double deltaTime = time - previousTime;

            if (time > 0 && deltaTime > 0)
            {

                GameObject trackLink = bulldozerJoint.gameObject.GetComponentInChildren<AGXUnity.Model.Track>().gameObject;
                MessageUtil.UpdateTimeMsg(odometryMsg.header.stamp, time);

                odometryMsg.header.frame_id="world";
                odometryMsg.child_frame_id=$"{MachineName()}_tf/base_link";
                odometryMsg.pose.pose.position = trackLink.transform.position.To<FLU>();
                odometryMsg.pose.pose.orientation = trackLink.transform.rotation.To<FLU>();
                UpdateTwist(trackLink);
                previousTime = time;
            }
        }

        /// <summary>
        /// twist を、track_link を動かしている AGX の剛体の速度から埋める（位置の差分は使わない）。
        /// 点は pose と同じ点（track_link の原点）、座標は child_frame_id（base_link）の FLU。
        /// 計算は AGX の world（右手系）で行い、FLU には (x, y, z)_FLU = (z, x, y)_AGX で移す。
        /// これは Unity を経由した変換（AGX→Unity：x を反転、Unity→FLU：(z, −x, y)）を合わせたもので、
        /// 行列式 +1 の回転なので、擬ベクトルの角速度にもそのまま使える
        /// （AGXUnity の RigidBody.AngularVelocity は x を反転するだけで擬ベクトルとして扱っていないので使わない）。
        /// </summary>
        private void UpdateTwist(GameObject trackLink)
        {
            if (trackBody == null)
                trackBody = trackLink.GetComponentInParent<AGXUnity.RigidBody>();
            agx.RigidBody rb = trackBody != null ? trackBody.Native : null;
            if (rb == null)
            {
                odometryMsg.twist.twist.linear = new Vector3Msg();
                odometryMsg.twist.twist.angular = new Vector3Msg();
                return;
            }

            agx.Vec3 vCm = rb.getVelocity();
            agx.Vec3 w = rb.getAngularVelocity();
            agx.Vec3 pCm = rb.getCmPosition();
            agx.Vec3 p = AGXUnity.Utils.Extensions.ToHandedVec3(trackLink.transform.position);

            // v_p = v_cm + ω × (p − p_cm)（AGX の world）
            double rx = p.x - pCm.x, ry = p.y - pCm.y, rz = p.z - pCm.z;
            double vx = vCm.x + (w.y * rz - w.z * ry);
            double vy = vCm.y + (w.z * rx - w.x * rz);
            double vz = vCm.z + (w.x * ry - w.y * rx);

            // AGX の world → FLU の world
            Vector3 vWorld = new Vector3((float)vz, (float)vx, (float)vy);
            Vector3 wWorld = new Vector3((float)w.z, (float)w.x, (float)w.y);

            // FLU の world → base_link（pose の姿勢の逆回転）
            QuaternionMsg q = odometryMsg.pose.pose.orientation;
            Quaternion qInv = Quaternion.Inverse(new Quaternion((float)q.x, (float)q.y, (float)q.z, (float)q.w));
            Vector3 vBody = qInv * vWorld;
            Vector3 wBody = qInv * wWorld;

            odometryMsg.twist.twist.linear = new Vector3Msg(vBody.x, vBody.y, vBody.z);
            odometryMsg.twist.twist.angular = new Vector3Msg(wBody.x, wBody.y, wBody.z);
        }

        private AGXUnity.RigidBody trackBody;

        protected override string MachineName()
        {
            return this.gameObject.name;
        }
        protected override string TopicPhrase()
        {
            return "/global_pose";
        }
        protected override uint Frequency()
        {
            return frequency;
        }
    }
}
