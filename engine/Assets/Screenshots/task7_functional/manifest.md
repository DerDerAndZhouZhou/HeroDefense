# Task 7 functional screenshot manifest

These are readable placeholder-functional captures, not final art. Each capture was taken synchronously while the Unity Editor was paused so the image and debug snapshot refer to the same frame.

| File | Captured phase / debug snapshot | Assertion evidenced |
| --- | --- | --- |
| `01_opening_flight_buff_perspective.png` | `OpeningApproach; opening=0.30; people=1; attack=36` | Opening uses the back-facing flight presentation and uncollected Buff objects are perspective-scaled along the approach. |
| `02_left_branch_full_width_attack.png` | `BridgeCombat; current=Left; playerX=-0.46; latest coverage=8; left tracers=56; right tracers=0` | The selected Left volley covers all eight canonical slots and has no active Right tracer. |
| `03_reward_in_flight.png` | `BridgeCombat; rewardInFlight=true; rewardApplied=0; rewardCount=1; progress=0.025641; playerX=-0.46` | Reward visual exists and is travelling toward the current player before the one-shot arrival event applies stats. |
| `04_right_batch_4x8.png` | `BridgeCombat; rows=4; alive=32; enemy slot coverage=8; current=Left` | Right-side normal encounter renders four rows of eight snapshot enemies while Left is selected. |
| `05_gate_charging_after_natural_clear.png` | `BridgeCombat; gateActive=true; gateState=GateCharging; gateValue=0; alive=0; visible obstacles=3` | After the preceding Right-lane enemies naturally clear, the gate enters its initial charging frame while the existing obstacle presentation root remains visible. |
| `06_gate_charging_value.png` | `BridgeCombat; gateActive=true; gateState=GateCharging; gateValue=1; latest volley=222; latest branch=Right` | Gate charging is visible and increments from a unique logical Right volley. |
| `07_gate_crossing_application.png` | `BridgeCombat; gateActive=false; current=Right; attack 72 -> 139; result=(none)` | Crossing on Right removes the gate visual and applies the accumulated snapshot effect exactly on the gate-applied event. |
| `08_boss_with_hp.png` | `FinaleBoss; bossHp=350; rows=16; alive=1; result=(none)` | Boss presentation is synchronized from the Boss snapshot and exposes readable current HP. |
| `09_fail_result.png` | `ResultFail; result=Fail; alive=32; challenge=2; clears=0` | Contact failure switches to the fail result presentation while preserving final snapshot evidence. |
| `10_win_result.png` | `ResultWin; result=Win; attack=177; challenge=2; clears=1; bossHp=0; actual Boss active=false; BossHp text=0/489` | Boss defeat switches to the win result presentation, retires the actual Boss visual with zero health, and increments clear evidence once. |
