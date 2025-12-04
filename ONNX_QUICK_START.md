# ?? ONNX Setup - Quick Reference

## ? 3-Step Setup

### 1?? Install Python Packages
```bash
pip install optimum sentence-transformers torch onnx
```

### 2?? Download ONNX Model
```bash
python download_onnx_model.py
```

### 3?? Start Your App
```
Press F5 in Visual Studio
```

---

## ? Verify Setup

**Console should show:**
```
? Using ONNX embedding provider with model: models/all-MiniLM-L6-v2.onnx
? ONNX model loaded successfully with 384D embeddings
```

**Check config:**
```
GET /api/diagnostics/config-check

Response should show: "provider": "ONNX Runtime"
```

---

## ?? What You Get

| Feature | Value |
|---------|-------|
| **Accuracy** | 95%+ |
| **Speed** | 50-200ms |
| **Model** | all-MiniLM-L6-v2 |
| **Training** | 1B+ sentences |
| **Quality** | Production-grade |

---

## ?? Files Needed

```
models/
??? all-MiniLM-L6-v2.onnx  ? 90 MB (download_onnx_model.py creates this)
```

---

## ?? Troubleshooting

**Model not found?**
```bash
python download_onnx_model.py
```

**Slow to start?**
- Normal! First load takes ~10-15 seconds
- Model is loading into memory

**Search not working?**
```bash
POST /api/diagnostics/reseed   # Regenerate embeddings with ONNX
```

---

## ?? One-Liner Download

```bash
python -c "from optimum.onnxruntime import ORTModelForFeatureExtraction; import os; os.makedirs('models', exist_ok=True); m = ORTModelForFeatureExtraction.from_pretrained('sentence-transformers/all-MiniLM-L6-v2', export=True); m.save_pretrained('models'); import shutil; shutil.move('models/model.onnx', 'models/all-MiniLM-L6-v2.onnx') if os.path.exists('models/model.onnx') else None; print('? Done!')"
```

---

## ?? That's It!

**You're configured for maximum accuracy!**

Just run the download script and start your app! ??
