# Cross-Haptic Feedback System

## Overview

원격 조작 및 디지털 트윈 환경을 위한 양방향 햅틱 피드백 시스템.

사용자의 손동작을 Unity 가상 환경에 실시간으로 동기화하고, 가상 객체와의 접촉에서 발생하는 반력을 물리적인 저항으로 전달하는 것을 목표로 개발. 단순 진동 방식과 달리 접촉력의 크기와 방향을 관절 토크로 변환하는 Force Feedback 방식에 중점을 둠.

- **Project:** Capstone Design
- **Period:** 2025.09 – 2026.06
- **Team:** AIM

<p align="center">
  <img src="Docs/README/system-cad.png" alt="전체 시스템 CAD 설계" width="260">
  <img src="Docs/README/tracking-frame-prototype.png" alt="실제 제작한 추적 프레임" width="400">
  <br>
  <sub>전체 시스템 CAD 설계 및 추적 프레임 프로토타입</sub>
</p>

## System Architecture

6-DOF 추적 프레임, 손가락 기구부, ESP32 및 Unity 기반 가상 환경으로 구성. 전체 시스템은 관절 센서 데이터를 이용한 모션 추적 경로와 가상 접촉력을 관절 토크로 변환하는 힘 피드백 경로로 설계.

```text
Joint Sensors → Forward Kinematics / Finger Mapping → Unity Hand Model
      ↑                                                      ↓
Haptic Device ← Motor Control ← Joint Torque ← Virtual Contact Force
```

- **Communication:** ESP32를 중심으로 관절 센서 데이터와 제어 명령을 전달. 모션 추적 데이터는 Unity로 전송하고, Unity에서 계산한 3차원 힘 벡터는 ESP32로 반환. 목표 통신 지연은 20 ms 이내.
- **Simulation:** Unity 기반 손 모델 동기화, 가상 객체와의 충돌 감지 및 접촉력 연산.
- **Actuation:** ESP32에서 계산한 토크 명령을 ODrive 모터 드라이버를 통해 BLDC 모터에 전달.

위 흐름도는 전체 시스템의 설계 구조를 나타냄.

## Hardware Design

### 6-DOF Tracking Frame

Base, Axis 2, Axis 3 모터와 말단의 3축 Gimbal Wrist로 구성된 추적 프레임. Base 및 두 개의 링크 관절을 이용해 손목 위치를 추적하고, 말단 짐벌 구조를 통해 손목의 회전 자유도를 확보하도록 설계. 주요 링크의 길이는 각각 250 mm.

관절 하우징과 링크 등 주요 기구부를 CAD로 설계하고 3D 프린팅으로 제작. 관절별 구동부에는 다음 감속기 구조를 적용하도록 설계.

<div align="center">

| Joint | Gear Type | Reduction Ratio |
| :---: | :---: | :---: |
| Axis 1 (Base) | Planetary Gear | 7.0:1 |
| Axis 2, 3 | Compound Planetary Gear | 9.61:1 |

</div>

<p align="center">
  <img src="Docs/README/tracking-frame-joint-assembly.jpg" alt="추적 프레임 관절 조립" width="250">
  <img src="Docs/README/tracking-frame-gear-design.png" alt="관절별 유성기어 감속기 단면" width="400">
  <br>
  <sub>관절 구동부 조립(좌) 및 감속기 설계(우)</sub>
</p>

### Finger Mechanism

엄지, 검지, 중지의 움직임을 추적하기 위한 착용형 기구부.

- **9-Link Mechanism:** 손가락의 2축 굽힘 운동을 기계적 링크 운동으로 전달하는 구조.
- **Base Splay Link:** 손가락의 측면 벌어짐을 측정하는 1-DOF 링크. 굽힘과 측면 운동을 구분하여 추적하도록 설계.

<p align="center">
  <img src="Docs/README/finger-mechanism-cad.png" alt="손가락 기구부 CAD 설계" width="350">
  <img src="Docs/README/finger-mechanism-prototype.jpg" alt="실제 착용한 손가락 기구부" width="230">
  <br>
  <sub>손가락 기구부 CAD 설계 및 실제 제작 결과</sub>
</p>

9-Link Mechanism의 평면 기구학적 자유도는 링크 9개(고정 링크 포함), 1자유도 관절 11개를 기준으로 계산.

$$
M = 3(9-1)-2(11)=2
$$

2자유도 굽힘 기구부에 독립적인 1자유도 벌어짐 관절을 추가하여 굽힘과 측면 운동을 구분.

<p align="center">
  <img src="Docs/README/finger-linkage-model.png" alt="9-Link Mechanism 기구학 모델" width="460">
  <br>
  <sub>손가락 굽힘 기구부의 링크 구조 및 자유도</sub>
</p>

## Software & Control

### Forward Kinematics & Motion Tracking

Base 회전각 $\theta_1$과 두 링크의 관절각 $\theta_2,\theta_3$를 이용하여 말단의 3차원 위치를 계산. 아래 식은 Base 높이와 말단 오프셋을 제외한 발표자료의 기본 2-Link 기구학 모델이며, $L_2=L_3=250\,\mathrm{mm}$.

$$
\begin{aligned}
r &= L_2\cos\theta_2 + L_3\cos(\theta_2+\theta_3)\\
x &= r\cos\theta_1\\
y &= r\sin\theta_1\\
z &= L_2\sin\theta_2 + L_3\sin(\theta_2+\theta_3)
\end{aligned}
$$

말단의 3축 Gimbal Wrist는 회전 센서를 이용해 손목의 자세를 해석하도록 설계. 위치 및 회전 정보를 Unity 손 모델의 동기화에 활용.

손가락 굽힘은 엔코더 데이터를 기준 위치와 최대 굽힘 위치에 대해 정규화하여 Curl 값으로 변환.

$$
\mathrm{Curl}=\frac{C_{\mathrm{current}}-C_{\mathrm{zero}}}{C_{\mathrm{curled}}-C_{\mathrm{zero}}}
\qquad (0\leq\mathrm{Curl}\leq1)
$$

측면 벌어짐은 독립적인 회전 센서로 측정하고, 굽힘 기구학으로 얻은 위치에 회전 변환을 적용하여 손가락 끝점의 위치를 해석.

<p align="center">
  <img src="Docs/README/tracking-frame-kinematics.png" alt="추적 프레임의 링크 길이 및 관절 각도" width="460">
  <br>
  <sub>추적 프레임의 기구학적 모델</sub>
</p>

### Gravity & Friction Compensation

기구부의 자중과 기어박스의 마찰로 인해 발생하는 저항을 줄이기 위한 보상 제어. 사용자의 움직임을 방해하는 기구 자체의 저항을 줄여 햅틱 장치의 투명성(Haptic Transparency)을 높이는 것이 목적.

**Gravity Compensation**

매니퓰레이터의 동역학 관계는 다음과 같이 표현.

$$
M(q)\ddot{q}+C(q,\dot{q})\dot{q}+G(q)=\tau
$$

여기서 $M$은 관성행렬, $C$는 코리올리·원심력 관련 항의 행렬, $G$는 중력 토크 벡터. 링크 질량, 무게중심 및 관절 자세를 기반으로 중력항 $G(q)$를 계산하고, 이에 대응하는 토크를 피드포워드 방식으로 인가.

<p align="center">
  <img src="Docs/README/gravity-compensation.png" alt="링크 및 관절의 중력 보상 모델" width="430">
  <br>
  <sub>중력 보상을 위한 링크별 하중 및 관절 모델</sub>
</p>

**Friction Compensation**

관절의 운동 방향을 기반으로 기어박스 및 모터 구동부의 마찰 보상 토크를 추정. 발표자료의 운동 방향 기반 보상 모델은 다음과 같음.

$$
\hat{\tau}_f=\tau_k\,\mathrm{sgn}(\dot{q}),
\qquad
\tau_{\mathrm{comp}}=\tau_{\mathrm{prev}}+K_f\hat{\tau}_f
$$

$\tau_k$는 마찰 토크 추정 계수, $\tau_{\mathrm{prev}}$는 보상 적용 전 토크. 보상 계수 $K_f$는 0.8로 설정하여 기구적 저항을 줄이도록 설계.

### Force Feedback Control

Unity에서 가상 손 모델의 접촉점과 객체 표면의 충돌을 감지하고, 여러 접촉점 중 최대 침투 깊이 $x=d_{\max}$를 사용하여 반력을 계산. 접촉력은 강성과 감쇠를 반영한 모델로 표현.

$$
F=kx+Dv
$$

$k$는 객체의 강성 계수, $D$는 감쇠 계수, $v$는 침투 방향의 속도. 계산된 반력의 3차원 힘 벡터를 Unity 월드 좌표계에서 추적 프레임의 기준 좌표계 및 ESP32 제어 축에 맞게 변환.

작업 공간의 힘 벡터는 위치 Jacobian의 전치행렬을 이용하여 3개 구동 관절의 토크로 변환.

$$
J(q)=\frac{\partial\mathbf{p}}{\partial q},
\qquad
\boldsymbol{\tau}_{\mathrm{ff}}=J(q)^T\mathbf{F}
$$

여기서 $q=(\theta_1,\theta_2,\theta_3)^T$, $\mathbf{F}=(F_x,F_y,F_z)^T$이며, 위치 Jacobian과 힘 벡터는 동일한 기준 좌표계에서 표현.

<p align="center">
  <img src="Docs/README/force-feedback-model.png" alt="가상 접촉 반력 및 관절 토크 변환" width="680">
  <br>
  <sub>가상 접촉 반력의 관절 토크 변환 및 중력 보상 토크 합산</sub>
</p>

관절 토크를 각 모터의 감속비(7.0:1, 9.61:1)와 축 방향에 맞게 변환. Base는 힘 피드백 토크를, Axis 2·3은 중력 보상과 힘 피드백 토크를 합산하는 구조로 설계.

### Finger Force Feedback

손가락 기구부의 기구학 모델을 기반으로 손가락 끝점과 가상 객체 간의 접촉 및 침투 깊이를 계산. 객체별 강성 계수에 따라 모터의 저항 토크를 조절.

$$
\tau_{\mathrm{motor}}=K_p\cdot\mathrm{Depth}
$$

$K_p$는 강성 렌더링 계수, $\mathrm{Depth}$는 침투 깊이. 접촉 시점의 Curl 값과 침투 깊이에 따른 Yield Ratio를 이용하여 가상 표면의 굽힘 한계값을 조절하는 방식으로 강체, 연체, 탄성체의 서로 다른 저항 특성을 모사하도록 설계.

## Prototype & Testing

### Tracking Frame

실제 제작한 추적 프레임을 대상으로 중력·마찰 보상, 실시간 모션 추적 및 가상 객체 접촉에 따른 힘 피드백 기능을 테스트. 관절 구동부의 보상 제어와 Unity 환경에서 계산한 반력의 관절 토크 출력을 중심으로 기능별 동작을 확인.

<p align="center">
  <img src="Docs/README/tracking-frame-feedback.png" alt="추적 프레임 힘 피드백 테스트" width="560">
  <br>
  <sub>Unity 가상 환경과 연동한 추적 프레임의 힘 피드백 테스트</sub>
</p>

### Finger Mechanism

손가락 기구부를 대상으로 엔코더 기반 모션 추적과 힘 피드백 기능을 테스트. 손가락의 굽힘 움직임에 따른 Unity 손 모델의 동기화 및 기구부의 반력 전달을 중심으로 기능별 동작을 확인.

<p align="center">
  <img src="Docs/README/finger-motion-tracking.png" alt="손가락 모션 추적 테스트" width="330">
  <img src="Docs/README/finger-feedback.png" alt="손가락 힘 피드백 테스트" width="340">
  <br>
  <sub>손가락 모션 추적(좌) 및 힘 피드백 테스트(우)</sub>
</p>

## Design Considerations

- **Motor Protection:** 모터 구속(Stall) 시 역기전력 감소에 따른 전류 증가와 발열을 고려하여 전류 제한(Current Limit)을 적용. 최대 반력 출력과 구동부 보호 사이의 균형을 고려.
- **Structural Stiffness:** PLA 기반 3D 프린팅 프레임은 하중에 따라 탄성 변형이 발생할 수 있으므로 반력 전달 시 소재와 기구부의 강성을 주요 설계 요소로 고려.
- **Haptic Transparency:** 자중 및 마찰에 의한 저항을 보상하여 사용자의 자유로운 움직임을 지원하고, 가상 접촉에서 발생하는 반력을 전달하는 데 중점.
- **Feedback Characteristics:** 미세한 표면 질감보다는 원격 조작에 필요한 거시적인 접촉 압력과 방향성 있는 저항감 구현에 집중.

## Contributors

최승범 · 이승우 · 설재훈 · 이민권 (Team AIM)
