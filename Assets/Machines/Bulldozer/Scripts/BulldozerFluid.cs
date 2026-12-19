using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PWRISimulator.ROS
{
    /// <summary>
    /// ブルドーザの油圧を保持する
    /// </summary>
    public class BulldozerFluid : MonoBehaviour
    {
        [Header("Hydraulic Actuators")]
        public HydraulicActuator leftSprocketControl;
        public HydraulicActuator rightSprocketControl;
        public HydraulicActuator bladeLiftControl;
        public HydraulicActuator leftbladeAngleControl;
        public HydraulicActuator rightbladeAngleControl;
        public HydraulicActuator bladeTiltControl;

        /// <summary>
        /// <param name="FluidPressures">値を更新するクラス.現在は全て同じ計算で更新する想定で配列にしているが、個別の計算が発生するのであれば分けること</param> 
        /// </summary>
        private FluidPressure[] fluidPressures = new FluidPressure[6];

        // アクセス用プロパティ
        public FluidPressure LiftUp { get=>fluidPressures[0]; }
        public FluidPressure LiftDown { get=>fluidPressures[1]; }
        public FluidPressure TiltForward { get=>fluidPressures[2]; }
        public FluidPressure TiltBackward { get=>fluidPressures[3]; }
        public FluidPressure AngleRight { get=>fluidPressures[4]; }
        public FluidPressure AngleLeft { get=>fluidPressures[5]; }

        // ---- OperaSim-AGX-TAI で追加：メイン圧を計算する（パイロット圧は 0 のまま） ----
        // シーンの HydraulicActuator の constraint が空のときは、同じ GameObject の BulldozerJoints の拘束を使う。
        // 圧力 = |拘束の軸の力| ÷ 受圧面積（HydraulicActuator の式）。力の向きで押す側（Upper、ヘッド側の面積）か
        // 引く側（Lower、ロッド側の面積）を選び、もう一方は 0。軸の力は joint_states の effort と同じ（range に当たっていないとき）。
        // 寸法（cylinderDiameter・rodDiameter）はシーンの値（本家の既定 0.1 m・0.05 m）で、実機の寸法ではない。
        private BulldozerJoints joints;

        /// <summary>メイン圧（fluidPressures の MainFluidPressure）を、今の拘束の力から計算し直す。</summary>
        public void UpdateMainPressures()
        {
            BindConstraints();
            SetMain(0, 1, bladeLiftControl);        // lift：[0] 押す側・[1] 引く側
            SetMain(2, 3, bladeTiltControl);        // tilt：[2] 押す側・[3] 引く側
            SetMain(4, 5, rightbladeAngleControl);  // angle（右のシリンダ。joint_states の angle_joint と同じ）：[4] 押す側・[5] 引く側
        }

        void BindConstraints()
        {
            if (joints == null)
                joints = GetComponent<BulldozerJoints>();
            if (joints == null)
                return;
            if (bladeLiftControl != null && bladeLiftControl.constraint == null)
                bladeLiftControl.constraint = joints.bladeLift?.constraint;
            if (bladeTiltControl != null && bladeTiltControl.constraint == null)
                bladeTiltControl.constraint = joints.bladeTilt?.constraint;
            if (rightbladeAngleControl != null && rightbladeAngleControl.constraint == null)
                rightbladeAngleControl.constraint = joints.bladeAngleRight?.constraint;
        }

        void SetMain(int upper, int lower, HydraulicActuator actuator)
        {
            if (actuator == null || actuator.constraint == null || actuator.constraint.Native == null)
            {
                fluidPressures[upper].MainFluidPressure = 0.0;
                fluidPressures[lower].MainFluidPressure = 0.0;
                return;
            }
            fluidPressures[upper].MainFluidPressure = actuator.GetUpperPressure().MainFluidPressure;
            fluidPressures[lower].MainFluidPressure = actuator.GetLowerPressure().MainFluidPressure;
        }
    }
}
