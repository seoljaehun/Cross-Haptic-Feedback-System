# Cross-Haptic Feedback System

**원격 조작 및 디지털 트윈 환경을 위한 양방향 햅틱 피드백 시스템**

Capstone Design · 2025.09 – 2026.06 · Team AIM  
최승범, 이승우, **설재훈**, 이민권

## Overview

사용자의 손동작을 Unity 가상 환경에 실시간으로 동기화하고, 가상 객체와의 접촉에서 발생하는 반력을 물리적인 저항으로 전달하기 위한 양방향 햅틱 피드백 시스템을 개발하였다.

6-DOF 추적 프레임과 착용형 손가락 기구부를 설계 및 제작하고, 관절 기구학, 중력·마찰 보상 및 접촉력 기반 토크 제어를 적용하였다.

<p align="center">
  <a href="Docs/README/system-cad.png"><img src="Docs/README/system-cad.png" alt="전체 시스템 CAD 설계" width="260"></a>
  <a href="Docs/README/tracking-frame-prototype.png"><img src="Docs/README/tracking-frame-prototype.png" alt="실제 제작한 추적 프레임" width="400"></a>
  <br>
  <sub>Overall system CAD design and tracking frame prototype</sub>
</p>

## Problem Statement

원격 조작 및 디지털 트윈 환경에서 사용자의 움직임을 정확하게 전달하는 것뿐만 아니라, 가상 객체와의 접촉에서 발생하는 힘을 물리적으로 전달하는 것도 중요하다.

단순 진동 방식은 접촉력의 크기와 방향을 관절의 저항으로 직접 표현하기 어렵다. 또한 착용형 햅틱 기구의 자중과 구동부 마찰은 사용자의 움직임을 제한하고 힘 피드백의 투명성을 저하시킬 수 있다.

본 프로젝트에서는 모션 추적과 관절 토크 기반 Force Feedback을 결합하고, 기구 자체에서 발생하는 저항을 보상하는 시스템을 설계하였다.

## Method

### System Architecture

전체 시스템은 6-DOF 추적 프레임, 손가락 기구부, ESP32 및 Unity 기반 가상 환경으로 구성된다. 모션 추적 경로와 접촉력 피드백 경로는 다음과 같이 설계하였다.

```text
Joint Sensors → Forward Kinematics / Finger Mapping → Unity Hand Model
      ↑                                                      ↓
Haptic Device ← Motor Control ← Joint Torque ← Virtual Contact Force
```

- **Motion Tracking:** 관절 센서 데이터를 이용하여 손목 및 손가락의 움직임을 해석하고 Unity의 가상 손 모델에 반영한다.
- **Simulation:** 가상 객체와의 충돌을 감지하고 접촉에 따른 반력을 계산한다.
- **Communication:** ESP32를 중심으로 관절 데이터와 3차원 힘 벡터를 교환하도록 설계하였다. 목표 통신 지연은 20 ms 이내이다.
- **Actuation:** ESP32에서 계산한 토크 명령을 ODrive 모터 드라이버를 통해 BLDC 모터에 전달한다.

### Hardware Design

#### 6-DOF Tracking Frame

Base 및 두 링크 관절로 손목의 위치를 추적하고, 말단의 3축 Gimbal Wrist를 통해 회전 자유도를 확보하는 구조로 설계하였다. 주요 링크의 길이는 각각 250 mm이며, 관절 하우징과 링크 등을 CAD로 설계하고 3D 프린팅으로 제작하였다.

<div align="center">

| Joint | Gear Type | Reduction Ratio |
|:---:|:---:|:---:|
| Axis 1 (Base) | Planetary Gear | 7.0:1 |
| Axis 2, 3 | Compound Planetary Gear | 9.61:1 |

</div>

<p align="center">
  <a href="Docs/README/tracking-frame-joint-assembly.jpg"><img src="Docs/README/tracking-frame-joint-assembly.jpg" alt="추적 프레임 관절 조립" width="250"></a>
  <a href="Docs/README/tracking-frame-gear-design.png"><img src="Docs/README/tracking-frame-gear-design.png" alt="관절별 유성기어 감속기 단면" width="400"></a>
  <br>
  <sub>Joint assembly and planetary gear design</sub>
</p>

#### Finger Mechanism

엄지, 검지, 중지의 움직임을 추적하기 위한 착용형 손가락 기구부를 설계하였다.

- **9-Link Mechanism:** 손가락의 2자유도 굽힘 운동을 전달하는 링크 기구.
- **Base Splay Link:** 손가락의 측면 벌어짐을 측정하는 독립적인 1자유도 링크.

<p align="center">
  <a href="Docs/README/finger-mechanism-cad.png"><img src="Docs/README/finger-mechanism-cad.png" alt="손가락 기구부 CAD 설계" width="350"></a>
  <a href="Docs/README/finger-mechanism-prototype.jpg"><img src="Docs/README/finger-mechanism-prototype.jpg" alt="실제 착용한 손가락 기구부" width="230"></a>
  <br>
  <sub>Finger mechanism CAD design and wearable prototype</sub>
</p>

굽힘 기구부의 자유도는 고정 링크를 포함한 9개의 링크 및 11개의 1자유도 관절을 기준으로 평면 기구학의 자유도 식을 적용하여 계산하였다.

$$
M = 3(9-1)-2(11)=2
$$

<p align="center">
  <a href="Docs/README/finger-linkage-model.png"><img src="Docs/README/finger-linkage-model.png" alt="9-Link Mechanism 기구학 모델" width="460"></a>
  <br>
  <sub>Kinematic model of the 9-link mechanism</sub>
</p>

### Motion Tracking

#### Tracking Frame Kinematics

Base 회전각 $\theta_1$ 및 두 링크의 관절각 $\theta_2,\theta_3$을 이용하여 말단의 3차원 위치를 계산한다. 아래 식은 Base 높이와 말단 오프셋을 제외한 기본 2-Link 기구학 모델이며, 링크 길이는 $L_2=L_3=250\,\mathrm{mm}$이다.

$$
\begin{aligned}
r &= L_2\cos\theta_2 + L_3\cos(\theta_2+\theta_3)\\
x &= r\cos\theta_1\\
y &= r\sin\theta_1\\
z &= L_2\sin\theta_2 + L_3\sin(\theta_2+\theta_3)
\end{aligned}
$$

<p align="center">
  <a href="Docs/README/tracking-frame-kinematics.png"><img src="Docs/README/tracking-frame-kinematics.png" alt="추적 프레임의 링크 길이 및 관절 각도" width="460"></a>
  <br>
  <sub>Forward kinematic model of the tracking frame</sub>
</p>

말단의 3축 Gimbal Wrist는 회전 센서 데이터를 통해 손목의 자세를 해석하도록 설계하였다. 계산한 위치 및 회전 정보를 Unity 손 모델의 동기화에 활용한다.

#### Finger Motion Mapping

손가락 굽힘은 엔코더 데이터를 기준 위치 및 최대 굽힘 위치에 대해 정규화하여 Curl 값으로 변환한다.

$$
\mathrm{Curl}=\frac{C_{\mathrm{current}}-C_{\mathrm{zero}}}{C_{\mathrm{curled}}-C_{\mathrm{zero}}}
\qquad (0\leq\mathrm{Curl}\leq1)
$$

측면 벌어짐은 독립적인 회전 센서로 측정하며, 굽힘 기구학으로 얻은 위치에 회전 변환을 적용하여 손가락 끝점의 위치를 해석한다.

### Gravity & Friction Compensation

#### Gravity Compensation

기구부의 자중에 의한 관절 토크를 보상하기 위해 매니퓰레이터의 동역학 관계를 고려하였다.

$$
M(q)\ddot{q}+C(q,\dot{q})\dot{q}+G(q)=\tau
$$

$M$은 관성행렬, $C$는 코리올리 및 원심력 관련 행렬, $G$는 중력 토크 벡터이다. 링크의 질량, 무게중심 및 관절 자세를 기반으로 중력항 $G(q)$를 계산하고 이에 대응하는 토크를 피드포워드 방식으로 인가한다.

<p align="center">
  <a href="Docs/README/gravity-compensation.png"><img src="Docs/README/gravity-compensation.png" alt="링크 및 관절의 중력 보상 모델" width="430"></a>
  <br>
  <sub>Gravity compensation model</sub>
</p>

#### Friction Compensation

관절의 운동 방향을 기반으로 기어박스와 구동부의 마찰 토크를 추정하여 보상한다. 발표자료의 운동 방향 기반 보상 모델은 다음과 같다.

$$
\hat{\tau}_f=\tau_k\,\mathrm{sgn}(\dot{q}),
\qquad
\tau_{\mathrm{comp}}=\tau_{\mathrm{prev}}+K_f\hat{\tau}_f
$$

$\tau_k$는 마찰 토크 추정 계수, $\tau_{\mathrm{prev}}$는 보상 적용 전 토크이며, 보상 계수 $K_f$는 0.8로 설정하였다. 중력 및 마찰 보상의 목적은 기구 자체의 저항을 줄여 사용자의 자유로운 움직임을 지원하는 것이다.

### Force Feedback Control

#### Tracking Frame Force Feedback

Unity에서 가상 손 모델과 객체의 충돌을 감지하고, 여러 접촉점 중 최대 침투 깊이 $x=d_{\max}$를 이용하여 강성 및 감쇠 기반의 반력을 계산한다.

$$
F=kx+Dv
$$

$k$는 객체의 강성 계수, $D$는 감쇠 계수, $v$는 침투 방향의 속도이다. 계산된 3차원 힘 벡터를 추적 프레임의 기준 좌표계로 변환한 뒤 위치 Jacobian의 전치행렬을 이용하여 구동 관절의 토크로 변환한다.

$$
J(q)=\frac{\partial\mathbf{p}}{\partial q},
\qquad
\boldsymbol{\tau}_{\mathrm{ff}}=J(q)^T\mathbf{F}
$$

여기서 $q=(\theta_1,\theta_2,\theta_3)^T$, $\mathbf{F}=(F_x,F_y,F_z)^T$이며, Jacobian과 힘 벡터는 동일한 기준 좌표계에서 표현한다.

<p align="center">
  <a href="Docs/README/force-feedback-model.png"><img src="Docs/README/force-feedback-model.png" alt="가상 접촉 반력 및 관절 토크 변환" width="680"></a>
  <br>
  <sub>Virtual contact force and joint torque mapping</sub>
</p>

각 관절 토크는 감속비와 모터 축 방향에 맞게 변환한다. Base에는 힘 피드백 토크를, Axis 2·3에는 중력 보상과 힘 피드백 토크를 합산하는 구조로 설계하였다.

#### Finger Force Feedback

손가락 끝점과 가상 객체 간 접촉 및 침투 깊이를 계산하고, 객체의 강성에 따라 모터의 저항 토크를 조절한다.

$$
\tau_{\mathrm{motor}}=K_p\cdot\mathrm{Depth}
$$

$K_p$는 강성 렌더링 계수, $\mathrm{Depth}$는 침투 깊이이다. 접촉 시점의 Curl 값과 침투 깊이에 따른 Yield Ratio를 이용하여 가상 표면의 굽힘 한계를 조절하고, 강체, 연체 및 탄성체의 서로 다른 저항 특성을 표현하도록 설계하였다.

## Prototype & Testing

### Tracking Frame

실제 제작한 추적 프레임을 대상으로 다음과 같은 기능별 테스트를 수행하였다.

- 중력 및 마찰 보상 제어.
- 관절 센서 기반 실시간 모션 추적.
- 가상 객체의 접촉력에 따른 관절 토크 출력.

<p align="center">
  <a href="Docs/README/tracking-frame-feedback.png"><img src="Docs/README/tracking-frame-feedback.png" alt="추적 프레임 힘 피드백 테스트" width="560"></a>
  <br>
  <sub>Tracking frame force feedback test in Unity</sub>
</p>

### Finger Mechanism

엔코더 기반 손가락 굽힘 추적과 Unity 손 모델 동기화, 접촉 시 기구부의 저항 토크 출력을 테스트하였다.

<p align="center">
  <a href="Docs/README/finger-motion-tracking.png"><img src="Docs/README/finger-motion-tracking.png" alt="손가락 모션 추적 테스트" width="330"></a>
  <a href="Docs/README/finger-feedback.png"><img src="Docs/README/finger-feedback.png" alt="손가락 힘 피드백 테스트" width="340"></a>
  <br>
  <sub>Finger motion tracking (left) and force feedback test (right)</sub>
</p>

## Design Considerations

- **Motor Protection:** 모터 구속 시 전류 증가 및 발열을 고려하여 전류 제한을 적용하였다.
- **Structural Stiffness:** PLA 기반 3D 프린팅 기구부의 소재 및 구조 강성을 반력 전달의 주요 설계 요소로 고려하였다.
- **Haptic Transparency:** 자중 및 마찰 보상을 통해 기구 자체의 저항을 줄이고 접촉 반력을 전달하는 데 중점을 두었다.
- **Feedback Characteristics:** 미세한 표면 질감보다 거시적인 접촉 압력과 방향성 있는 저항감의 구현에 집중하였다.
