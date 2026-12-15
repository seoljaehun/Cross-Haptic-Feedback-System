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

- **Communication:** ESP32 기반 CAN/Serial 통신을 통한 센서 데이터 및 모터 제어 명령 전달. 목표 통신 지연 20 ms 이내.
- **Simulation:** Unity 기반 손 모델 동기화, 가상 객체와의 충돌 감지 및 접촉력 연산.

위 흐름도는 전체 시스템의 설계 구조를 나타냄.

## Hardware Design

### 6-DOF Tracking Frame

Base, Axis 2, Axis 3 모터와 말단의 3축 Gimbal Wrist로 구성된 추적 프레임. Base 및 두 개의 링크 관절을 이용해 손목 위치를 추적하고, 말단 짐벌 구조를 통해 손목의 회전 자유도를 확보하도록 설계. 주요 링크의 길이는 각각 250 mm.

관절 하우징과 링크 등 주요 기구부를 CAD로 설계하고 3D 프린팅으로 제작. 모터와 기어 구동부를 관절 구조에 조립하여 모션 추적 및 반력 전달에 활용.

<p align="center">
  <img src="Docs/README/tracking-frame-joint-assembly.jpg" alt="추적 프레임 관절 조립" width="320">
  <br>
  <sub>Base 및 관절 구동부 조립</sub>
</p>

### Finger Mechanism

엄지, 검지, 중지의 움직임을 추적하기 위한 착용형 기구부.

- **9-Link Mechanism:** 손가락의 2축 굽힘 운동을 기계적 링크 운동으로 전달하는 구조.
- **Base Splay Link:** 손가락의 측면 벌어짐을 측정하는 1-DOF 링크. 굽힘과 측면 운동을 구분하여 추적하도록 설계.

<p align="center">
  <img src="Docs/README/finger-mechanism-cad.png" alt="손가락 기구부 CAD 설계" width="270">
  <img src="Docs/README/finger-mechanism-prototype.jpg" alt="실제 착용한 손가락 기구부" width="230">
  <br>
  <sub>손가락 기구부 CAD 설계 및 실제 제작 결과</sub>
</p>

## Software & Control

### Forward Kinematics & Motion Tracking

관절 각도와 링크 길이를 이용한 정기구학(Forward Kinematics) 연산으로 추적 프레임의 말단 위치를 실시간 계산. 기구학적 관계는 관절 공간의 상태를 작업 공간의 위치로 변환하는 다음과 같은 형태로 표현 가능.

$$
\mathbf{p} = f_{\mathrm{FK}}(\mathbf{q})
$$

여기서 $\mathbf{q}$는 관절 각도 벡터, $\mathbf{p}$는 기준 좌표계에서의 말단 위치 벡터.

손가락 기구부의 엔코더 데이터는 0–1 범위로 정규화하여 Unity 손 모델의 굽힘(Curl) 값에 매핑. 이를 통해 센서 측정값을 가상 손 모델에서 사용하는 관절 움직임 표현으로 변환.

<p align="center">
  <img src="Docs/README/tracking-frame-kinematics.png" alt="추적 프레임의 링크 길이 및 관절 각도" width="460">
  <br>
  <sub>추적 프레임의 기구학적 모델</sub>
</p>

### Gravity & Friction Compensation

기구부의 자중과 기어박스의 마찰로 인해 발생하는 저항을 줄이기 위한 보상 제어. 사용자의 움직임을 방해하는 기구 자체의 저항을 줄여 햅틱 장치의 투명성(Haptic Transparency)을 높이는 것이 목적.

- **Gravity Compensation:** 링크 질량, 무게중심 및 관절 자세에 따른 중력 모멘트를 계산하고, 이에 대응하는 보상 토크를 피드포워드 방식으로 인가. 자세 변화에 따른 중력 부하를 반영.
- **Friction Compensation:** 관절의 운동 방향을 추정하여 기어박스의 정지 및 운동 마찰에 대응하는 보상 토크를 인가. 마찰 보상 비율은 80%로 설정.

<p align="center">
  <img src="Docs/README/gravity-compensation.png" alt="링크 및 관절의 중력 보상 모델" width="430">
  <br>
  <sub>중력 보상을 위한 링크별 하중 및 관절 모델</sub>
</p>

### Force Feedback Control

Unity에서 가상 손 모델과 객체 간의 접촉을 감지하고, 침투 깊이(Penetration Depth)와 객체의 강성(Stiffness)을 이용해 접촉 반력을 계산. 강성은 침투 깊이에 대한 반력의 크기를 결정하는 요소.

작업 공간에서 계산된 3차원 반력 벡터를 Jacobian Transpose를 이용해 관절 공간의 토크로 변환. 반력의 크기와 방향뿐 아니라 현재 관절 자세에 따른 기구학적 관계를 반영.

$$
\boldsymbol{\tau}_{\mathrm{ff}} = J(\mathbf{q})^{T}\mathbf{F}
$$

- $\mathbf{q}$: 관절 각도 벡터
- $J(\mathbf{q})$: 접촉점의 위치 Jacobian
- $\mathbf{F}$: 가상 접촉 반력 벡터
- $\boldsymbol{\tau}_{\mathrm{ff}}$: 힘 피드백 관절 토크

<p align="center">
  <img src="Docs/README/force-feedback-model.png" alt="가상 접촉 반력 및 관절 토크 변환" width="680">
  <br>
  <sub>가상 접촉 반력의 관절 토크 변환 및 중력 보상 토크 합산</sub>
</p>

힘 피드백 토크와 중력 보상 토크를 합산하여 접촉 반력을 출력하는 동시에 기구부의 자중에 의한 영향을 보상하도록 설계.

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
