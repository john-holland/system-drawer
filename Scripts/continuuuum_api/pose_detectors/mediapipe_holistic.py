"""MediaPipe Holistic → PoseTrack JSON. Weights download via MediaPipe; do not vendor .tflite."""

from __future__ import annotations

import tempfile
import urllib.request
from pathlib import Path
from typing import Any

from .posetrack import sample, write_track

# MediaPipe pose landmark index → Unity HumanBodyBones trait id
LANDMARK_TRAITS = {
    0: "Human:Head",
    11: "Human:LeftShoulder",
    12: "Human:RightShoulder",
    13: "Human:LeftLowerArm",
    14: "Human:RightLowerArm",
    15: "Human:LeftHand",
    16: "Human:RightHand",
    23: "Human:LeftUpperLeg",
    24: "Human:RightUpperLeg",
    25: "Human:LeftLowerLeg",
    26: "Human:RightLowerLeg",
    27: "Human:LeftFoot",
    28: "Human:RightFoot",
}

INSTALL_HINT = (
    "install mediapipe in the detector env "
    "(Python 3.12: pip install mediapipe). "
    "Do not use the default 3.14 interpreter."
)

HOLISTIC_TASK_URLS = (
    "https://storage.googleapis.com/mediapipe-models/"
    "holistic_landmarker/holistic_landmarker/float16/latest/holistic_landmarker.task",
    "https://huggingface.co/litert-community/MediaPipe-HolisticLandmarker/"
    "resolve/main/holistic_landmarker.task",
)
POSE_TASK_URLS = (
    "https://storage.googleapis.com/mediapipe-models/"
    "pose_landmarker/pose_landmarker_full/float16/latest/pose_landmarker_full.task",
    "https://huggingface.co/litert-community/MediaPipe-PoseLandmarker-Full/"
    "resolve/main/pose_landmarker_full.task",
)

_HOLISTIC = None
_LIVE_RUNNER = None


def set_live_pose_runner(fn):
    global _LIVE_RUNNER
    _LIVE_RUNNER = fn


def _landmark_list(pose: Any) -> list[Any]:
    if pose is None:
        return []
    if hasattr(pose, "landmark"):
        return list(pose.landmark)
    seq = list(pose)
    if seq and not hasattr(seq[0], "x") and hasattr(seq[0], "__iter__"):
        return list(seq[0])
    return seq


def samples_from_pose(pose: Any, time_ms: float) -> list[dict[str, Any]]:
    out: list[dict[str, Any]] = []
    landmarks = _landmark_list(pose)
    if not landmarks:
        return out
    hips = _hips_from(landmarks)
    out.append(sample("Human:Hips", time_ms, *hips))
    for idx, trait in LANDMARK_TRAITS.items():
        if idx >= len(landmarks):
            continue
        lm = landmarks[idx]
        out.append(sample(trait, time_ms, lm.x, lm.y, lm.z))
    return out


def _model_dir() -> Path:
    path = Path(tempfile.gettempdir()) / "mediapipe_models"
    path.mkdir(parents=True, exist_ok=True)
    return path


def _ensure_model(urls: tuple[str, ...] | str, filename: str) -> Path:
    dest = _model_dir() / filename
    min_size = 1_000_000
    if dest.is_file() and dest.stat().st_size >= min_size:
        return dest
    tmp = dest.with_suffix(dest.suffix + ".part")
    last_err: Exception | None = None
    url_list = (urls,) if isinstance(urls, str) else urls
    for url in url_list:
        for _ in range(3):
            try:
                urllib.request.urlretrieve(url, tmp)
                if tmp.is_file() and tmp.stat().st_size > 0:
                    tmp.replace(dest)
                    return dest
            except Exception as exc:  # noqa: BLE001
                last_err = exc
    raise RuntimeError(f"cannot download MediaPipe model {filename}: {last_err}")


class _LegacyHolistic:
    def __init__(self, video: bool = False):
        import mediapipe as mp  # type: ignore

        self._holistic = mp.solutions.holistic.Holistic(
            static_image_mode=not video,
            model_complexity=1,
            refine_face_landmarks=False,
        )

    def process_rgb(self, rgb: Any, time_ms: float = 0.0) -> Any:
        result = self._holistic.process(rgb)
        return result.pose_world_landmarks or result.pose_landmarks

    def close(self) -> None:
        self._holistic.close()


class _TasksHolistic:
    def __init__(self, video: bool = False):
        import mediapipe as mp  # type: ignore

        self._mp = mp
        self._video = video
        vision = mp.tasks.vision
        mode = vision.RunningMode.VIDEO if video else vision.RunningMode.IMAGE
        holistic_cls = getattr(vision, "HolisticLandmarker", None)
        if holistic_cls is not None:
            model = _ensure_model(HOLISTIC_TASK_URLS, "holistic_landmarker.task")
            options = vision.HolisticLandmarkerOptions(
                base_options=mp.tasks.BaseOptions(model_asset_path=str(model)),
                running_mode=mode,
            )
            self._landmarker = holistic_cls.create_from_options(options)
            self._kind = "holistic"
            return
        model = _ensure_model(POSE_TASK_URLS, "pose_landmarker_full.task")
        options = vision.PoseLandmarkerOptions(
            base_options=mp.tasks.BaseOptions(model_asset_path=str(model)),
            running_mode=mode,
            num_poses=1,
        )
        self._landmarker = vision.PoseLandmarker.create_from_options(options)
        self._kind = "pose"

    def process_rgb(self, rgb: Any, time_ms: float = 0.0) -> Any:
        import numpy as np

        rgb = np.ascontiguousarray(rgb)
        image = self._mp.Image(image_format=self._mp.ImageFormat.SRGB, data=rgb)
        if self._video:
            result = self._landmarker.detect_for_video(image, int(time_ms))
        else:
            result = self._landmarker.detect(image)
        pose = result.pose_world_landmarks or result.pose_landmarks
        return pose

    def close(self) -> None:
        closer = getattr(self._landmarker, "close", None)
        if callable(closer):
            closer()


def _make_holistic(video: bool = False):
    try:
        import mediapipe as mp  # type: ignore
    except ImportError as exc:
        raise RuntimeError(INSTALL_HINT) from exc
    if hasattr(mp, "solutions") and hasattr(mp.solutions, "holistic"):
        return _LegacyHolistic(video=video)
    if hasattr(mp, "tasks"):
        return _TasksHolistic(video=video)
    raise RuntimeError(INSTALL_HINT)


def _get_holistic():
    global _HOLISTIC
    if _HOLISTIC is None:
        _HOLISTIC = _make_holistic(video=False)
    return _HOLISTIC


def run_image(file_path: str, payload: dict[str, Any] | None = None) -> dict[str, Any]:
    """One RGB/BGR image → PoseTrack samples. Used by live-pose (no SQL)."""
    payload = payload or {}
    spec = (payload.get("model_spec") or "mediapipe_holistic@v1").strip()
    t_ms = float(payload.get("tMs") or payload.get("t_ms") or 0.0)
    if _LIVE_RUNNER is not None:
        return _LIVE_RUNNER(file_path, payload) or {}
    try:
        import cv2
    except ImportError as exc:
        raise RuntimeError("OpenCV is required for live pose (pip install opencv-python-headless).") from exc
    bgr = cv2.imread(file_path)
    if bgr is None:
        raise RuntimeError(f"cannot read image: {file_path}")
    rgb = cv2.cvtColor(bgr, cv2.COLOR_BGR2RGB)
    holistic = _get_holistic()
    pose = holistic.process_rgb(rgb, t_ms)
    samples = samples_from_pose(pose, t_ms)
    return {"modelSpec": spec, "tMs": t_ms, "samples": samples}


def run(file_path: str, payload: dict[str, Any]) -> dict[str, Any]:
    try:
        import cv2
    except ImportError as exc:
        raise RuntimeError("OpenCV is required for pose detect (pip install opencv-python-headless).") from exc

    spec = (payload.get("model_spec") or "mediapipe_holistic@v1").strip()
    out_dir = Path(file_path).parent / "posetracks"
    rec_id = payload.get("recording_id") or Path(file_path).stem
    out_path = out_dir / f"{rec_id}.posetrack.json"

    cap = cv2.VideoCapture(file_path)
    if not cap.isOpened():
        raise RuntimeError(f"cannot open video: {file_path}")

    fps = float(cap.get(cv2.CAP_PROP_FPS) or 0.0)
    use_meta_fps = 1.0 <= fps <= 120.0
    samples: list[dict[str, Any]] = []
    holistic = _make_holistic(video=True)
    last_ms = -1.0
    try:
        frame_i = 0
        while True:
            ok, frame = cap.read()
            if not ok:
                break
            rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
            pos_ms = float(cap.get(cv2.CAP_PROP_POS_MSEC) or 0.0)
            if pos_ms > 0.0:
                time_ms = pos_ms
            elif use_meta_fps:
                time_ms = frame_i * (1000.0 / fps)
            else:
                time_ms = frame_i * (1000.0 / 30.0)
            if time_ms <= last_ms:
                time_ms = last_ms + 1.0
            last_ms = time_ms
            pose = holistic.process_rgb(rgb, time_ms)
            samples.extend(samples_from_pose(pose, time_ms))
            frame_i += 1
    finally:
        holistic.close()
        cap.release()

    write_track(out_path, spec, samples)
    return {"pose_track_path": str(out_path), "sample_count": len(samples)}


def _hips_from(landmarks: list[Any]) -> tuple[float, float, float]:
    left = landmarks[23] if len(landmarks) > 24 else None
    right = landmarks[24] if len(landmarks) > 24 else None
    if left is None or right is None:
        return 0.0, 0.0, 0.0
    return ((left.x + right.x) * 0.5, (left.y + right.y) * 0.5, (left.z + right.z) * 0.5)
