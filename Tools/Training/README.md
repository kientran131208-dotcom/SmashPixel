# Huấn luyện RL

## Môi trường đang dùng

- Unity 6000.3.30f1 và com.unity.ml-agents 4.0.0.
- Python 3.10.12 riêng trong .venv-rl, PyTorch 2.5.1, grpcio 1.53.2.
- Python ML-Agents lấy từ nhánh release_23, commit a2777719560e4676be99e2ea128c5eb1fbeb3dbb. Commit này khai báo version 1.2.0.dev0. Protocol thực tế 1.5.0, kiểm tra qua log kết nối với Unity package 4.0.0.
- requirements-lock.txt lưu các bản cài thực tế. Các gói Python ML-Agents khóa theo Git commit chính thức.

## Tạo môi trường

Dùng uv đã có trên máy, trong thư mục SmashPixel.

```sh
uv python install 3.10.12
uv venv --python 3.10.12 .venv-rl
uv pip install --python .venv-rl/bin/python -r Tools/Training/requirements-lock.txt
```

## Sân huấn luyện

RLTrainingBuilder.Prepare dựng Assets/Art/Generated/ScratchFighters/RLTraining.unity từ sân chính. Mỗi nhân vật có Agent, BehaviorParameters SmashPixel, team 0/1 và DecisionRequester 5 fixed steps. Scene huấn luyện dùng hai policy, các chiêu và vật lý game hiện có.

Observation có 32 số. Action có hai nhánh discrete [3,8] — di chuyển trái/đứng/phải và hành động none/attack/strong/special/recovery/shield/dodge/jump. Mask áp dụng grounded, busy, vỡ khiên, lượt recovery và round lock.

Reward gồm ±0,002 mỗi damage thực nhận, ±1 mỗi stock, ±0,5 kết quả thắng/thua. Hồi sân thành công sau khi dùng recovery ngoài sân cộng 0,02, giới hạn một lần mỗi stock. Khiên/né tránh đòn không tạo reward damage. Đổi episode khởi động lại cả ván và đổi ngẫu nhiên bên xuất phát. Chỉ số ghi qua TensorBoard gồm damage, mất stock và đáp đất sau recovery.

## Chạy thử PPO và Self-Play

Bản config smoke chạy 20.000 bước để kiểm tra pipeline. Checkpoint này được gắn nhãn thử nghiệm, cần đánh giá thêm và train dài hơn để đánh giá năng lực.

Nếu dùng Unity đang mở, chạy lệnh rồi chọn SmashPixel → AI → Play RL Training trong Unity.

```sh
.venv-rl/bin/python Tools/Training/train_editor.py --run-id rl-new-run
```

Có thể chạy một checkout Unity riêng bằng --project. Cần dựng scene RLTraining trong checkout đó trước. Script khởi động trainer, đợi cổng editor 5004 sẵn sàng rồi mở headless editor, đóng tiến trình editor nó tạo khi trainer xong.

```sh
.venv-rl/bin/python Tools/Training/train_editor.py --run-id rl-new-run --project /absolute/path/to/training-checkout
```

Đầu ra nằm trong Artifacts/Training/results/<run-id>. Có checkpoint PyTorch, model ONNX, config và log TensorBoard. Dùng --resume với cùng run-id để tiếp tục checkpoint đã có.

## Đưa model vào game

Copy ONNX được chọn vào Assets/AI/Models/SmashPixelRL.onnx, rồi mở lại sân chính bằng menu SmashPixel → Prototype → Play Expanded Stage. Nút RL chỉ được mở khi model đã được gắn. Inference chạy cục bộ bằng Unity Inference Engine với Burst.

Hybrid tiếp tục cần ghi demonstration và config Behavioral Cloning, chưa triển khai trong bước RL.

## Nguồn

[Hướng dẫn cài ML-Agents](https://unity-technologies.github.io/ml-agents/Installation/), [mã nguồn release_23 đã khóa](https://github.com/Unity-Technologies/ml-agents/tree/a2777719560e4676be99e2ea128c5eb1fbeb3dbb), [cấu hình huấn luyện](https://unity-technologies.github.io/ml-agents/Training-Configuration-File/).
