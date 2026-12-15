# Cross-Haptic Feedback System

## Overview

원격 조작 및 디지털 트윈 환경을 위한 양방향 햅틱 피드백 시스템.

사용자의 손동작을 Unity 가상 환경에 동기화하고, 가상 객체와의 접촉에서 발생하는 반력을 물리적인 저항으로 전달하는 것을 목표로 개발.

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

6-DOF 추적 프레임, 손가락 기구부, ESP32 및 Unity 기반 가상 환경으로 구성. 관절 센서 데이터를 이용해 가상 손 모델의 자세를 갱신하고, 가상 접촉력을 관절 토크로 변환하여 물리적인 힘 피드백을 제공하는 구조.

```text
Joint Sensors → Forward Kinematics / Finger Mapping → Unity Hand Model
      ↑                                                      ↓
Haptic Device ← Motor Control ← Joint Torque ← Virtual Contact Force
```

- **Communication:** ESP32 기반 CAN/Serial 통신. 목표 통신 지연 20 ms 이내.
- **Simulation:** Unity 기반 손 모델 동기화 및 가상 객체와의 접촉 연산.

위 구성은 전체 시스템의 설계 구조이며, 추적 프레임과 손가락 기구부는 개별적으로 구현 및 테스트.

## Hardware Design

### 6-DOF Tracking Frame

Base, Axis 2, Axis 3 모터와 말단의 3축 Gimbal Wrist로 구성된 추적 프레임. 손목의 위치 및 회전 추적을 위해 설계했으며, 주요 링크의 길이는 각각 250 mm.

관절 하우징과 링크 등 주요 기구부를 3D 프린팅으로 제작하고 모터 및 기어 구동부를 조립.

<p align="center">
  <img src="Docs/README/tracking-frame-joint-assembly.jpg" alt="추적 프레임 관절 조립" width="320">
  <br>
  <sub>Base 및 관절 구동부 조립</sub>
</p>

### Finger Mechanism

엄지, 검지, 중지의 움직임을 추적하기 위한 착용형 기구부.

- **9-Link Mechanism:** 손가락의 2축 굽힘 운동을 위한 링크 구조.
- **Base Splay Link:** 손가락의 측면 벌어짐을 측정하는 1-DOF 링크.

<p align="center">
  <img src="Docs/README/finger-mechanism-cad.png" alt="손가락 기구부 CAD 설계" width="270">
  <img src="Docs/README/finger-mechanism-prototype.jpg" alt="실제 착용한 손가락 기구부" width="230">
  <br>
  <sub>손가락 기구부 CAD 설계 및 실제 제작 결과</sub>
</p>

## Software & Control

### Forward Kinematics & Motion Tracking

관절 각도와 링크 길이를 이용한 정기구학 연산으로 추적 프레임의 말단 위치를 실시간 계산.

손가락 기구부의 엔코더 데이터는 0–1 범위로 정규화하여 Unity 손 모델의 굽힘(Curl) 값에 매핑.

<p align="center">
  <img src="Docs/README/tracking-frame-kinematics.png" alt="추적 프레임의 링크 길이 및 관절 각도" width="460">
  <br>
  <sub>추적 프레임의 기구학적 모델</sub>
</p>

### Gravity & Friction Compensation

기구부의 자중과 기어박스의 마찰로 인해 발생하는 저항을 줄이기 위한 보상 제어.

- **Gravity Compensation:** 링크의 질량과 관절 자세에 따른 중력 토크를 계산하고 피드포워드 방식으로 보상.
- **Friction Compensation:** 관절의 운동 방향을 추정하여 기어박스의 정지 및 운동 마찰을 보상. 보상 비율은 80%로 설정.

<p align="center">
  <img src="Docs/README/gravity-compensation.png" alt="링크 및 관절의 중력 보상 모델" width="430">
  <br>
  <sub>중력 보상을 위한 링크별 하중 및 관절 모델</sub>
</p>

### Force Feedback Control

Unity에서 가상 손 모델과 객체 간의 접촉을 감지하고, 침투 깊이와 객체의 강성(Stiffness)을 이용해 접촉 반력을 계산.

계산된 3차원 반력 벡터를 Jacobian Transpose를 이용해 관절 토크로 변환.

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

## Prototype & Testing

### Tracking Frame

실제 제작한 추적 프레임을 대상으로 중력·마찰 보상, 실시간 모션 추적 및 가상 객체 접촉에 따른 힘 피드백 기능을 개별 테스트.

<p align="center">
  <img src="Docs/README/tracking-frame-feedback.png" alt="추적 프레임 힘 피드백 테스트" width="560">
  <br>
  <sub>Unity 가상 환경과 연동한 추적 프레임의 힘 피드백 테스트</sub>
</p>

### Finger Mechanism

손가락 관절 움직임에 따른 가상 손 모델의 동기화 및 손가락 힘 피드백 기능을 개별 테스트.

<p align="center">
  <img src="Docs/README/finger-motion-tracking.png" alt="손가락 모션 추적 테스트" width="330">
  <img src="Docs/README/finger-feedback.png" alt="손가락 힘 피드백 테스트" width="340">
  <br>
  <sub>손가락 모션 추적(좌) 및 힘 피드백 테스트(우)</sub>
</p>

## Limitations

- **System Integration:** 추적 프레임과 손가락 기구부의 개별 구현 및 테스트까지 진행했으며, 개발 기간의 제약으로 전체 시스템 통합은 미완료.
- **Motor Heating:** 모터 구속(Stall) 상태에서 발생하는 발열을 줄이기 위해 전류 제한을 적용. 이에 따라 최대 출력 반력에 제한 발생.
- **Structural Stiffness:** PLA 기반 3D 프린팅 프레임은 높은 하중에서 탄성 변형이 발생할 수 있음.
- **Haptic Feedback:** 하드웨어 제약으로 미세한 표면 질감 재현보다는 접촉 압력과 저항감 구현에 집중.
- **Validation:** 개별 기능 테스트를 수행했으며, 정량적 제어 성능 및 통합 시스템의 성능은 본 문서에서 제시하지 않음.

## Contributors

최승범 · 이승우 · 설재훈 · 이민권 (Team AIM)
