# Kokoro CPU synthesis performance

Two Linux x86-64 runs used an Intel Xeon Platinum 8573C host with a two-CPU cgroup quota, Sherpa-ONNX 1.13.8, CPU ONNX Runtime 1.28.2 and two configured inference threads. Each mode had a fresh process, one cold asset validation/session initialization and nine sequential identical prompts across precision modes. The repeat overlapped with cross-build work and illustrates the sensitivity to contention. No GPU was exposed.

| Trial | Precision | Cold initialization (ms) | Median synthesis (ms) | Median real-time factor | Median process CPU | Peak RSS (MiB) |
|---|---|---:|---:|---:|---:|---:|
| Initial | FP32 | 2674 | 1122 | 0.365 | 199% | 588.0 |
| Initial | INT8 | 1529 | 4303 | 1.441 | 199% | 394.1 |
| Repeat | FP32 | 4373 | 2060 | 0.571 | 199% | 594.8 |
| Repeat | INT8 | 1152 | 3553 | 1.246 | 199% | 395.6 |


Real-time factor divides synthesis wall time by the duration of the generated audio. Process CPU divides process CPU seconds by elapsed seconds, so 200% represents two logical CPUs. Peak RSS covers the benchmark process, including checks and audio buffers. Cold time includes file verification. Warm time measures synthesis only and excludes WAV writing, Windows playback and OCR.

## Initial paired measurements

| Sample | FP32 audio / wall | INT8 audio / wall |
|---|---:|---:|
| 01-american-female | 2.86 s / 1146 ms | 2.85 s / 4303 ms |
| 02-american-male | 2.82 s / 1122 ms | 2.79 s / 4351 ms |
| 03-british-female | 3.64 s / 1331 ms | 3.61 s / 5206 ms |
| 04-british-male | 5.08 s / 1702 ms | 5.10 s / 6689 ms |
| 05-long-narration | 11.63 s / 3925 ms | 11.55 s / 15439 ms |
| 06-short-fast-change | 0.84 s / 311 ms | 0.84 s / 1258 ms |
| 07-speed-slower | 3.11 s / 988 ms | 2.87 s / 4053 ms |
| 08-speed-faster | 2.01 s / 690 ms | 2.03 s / 2703 ms |
| 09-new-scene | 2.46 s / 962 ms | 2.48 s / 4015 ms |

The FP32 model was 325.6 MB and INT8 was 114.2 MB. INT8 reduced memory use but had a worse real-time factor in both trials. FP32 remains the default. The speed pair changed audio duration in the expected direction. All cases produced finite, audible-range PCM samples. Offline ASR recovered the short warning and most words in the American spot-checks. It struggled with the British voices, so these data do not support an acoustic quality ranking. The released WAVs permit direct comparison.

Sherpa offers separate NVIDIA CUDA builds with matched CUDA, cuDNN, ONNX Runtime and driver versions. That path would introduce additional binaries and provider initialization. CPU performance was sufficient to keep GPU optional, and the current bundle includes only the CPU path. There is no measured GPU latency or Windows gaming-overhead figure.

[Per-sample CSV](BENCHMARK_RESULTS.csv) · [Tests and limitations](TEST_REPORT.md)
