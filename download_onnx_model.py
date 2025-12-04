"""
ONNX Model Downloader for Semantic Search
Downloads and exports sentence-transformers model to ONNX format
"""

import os

print("=" * 60)
print("ONNX Model Exporter for Semantic Search")
print("=" * 60)
print()

# Check if packages are installed
try:
    from optimum.onnxruntime import ORTModelForFeatureExtraction
    from transformers import AutoTokenizer
    print("? Required packages found")
except ImportError:
    print("? Missing required packages!")
    print()
    print("Please install them first:")
    print("  pip install optimum sentence-transformers torch onnx")
    print()
    input("Press Enter to exit...")
    exit(1)

# Configuration
MODEL_NAME = "sentence-transformers/all-MiniLM-L6-v2"
OUTPUT_DIR = "models"

print(f"?? Downloading model: {MODEL_NAME}")
print(f"?? Output directory: {OUTPUT_DIR}")
print()

# Create output directory
os.makedirs(OUTPUT_DIR, exist_ok=True)
print(f"? Created directory: {OUTPUT_DIR}")

# Download and export model
print(f"? Downloading and exporting to ONNX (this may take a few minutes)...")
try:
    model = ORTModelForFeatureExtraction.from_pretrained(MODEL_NAME, export=True)
    tokenizer = AutoTokenizer.from_pretrained(MODEL_NAME)
    
    # Save to output directory
    model.save_pretrained(OUTPUT_DIR)
    tokenizer.save_pretrained(OUTPUT_DIR)
    
    print("? Model exported successfully!")
    print()
    
    # Rename model.onnx to all-MiniLM-L6-v2.onnx
    old_path = os.path.join(OUTPUT_DIR, "model.onnx")
    new_path = os.path.join(OUTPUT_DIR, "all-MiniLM-L6-v2.onnx")
    
    if os.path.exists(old_path):
        os.rename(old_path, new_path)
        print(f"? Renamed model.onnx ? all-MiniLM-L6-v2.onnx")
    
    # List all files
    print()
    print("?? Files in models/ directory:")
    print("-" * 60)
    
    for filename in os.listdir(OUTPUT_DIR):
        filepath = os.path.join(OUTPUT_DIR, filename)
        size_mb = os.path.getsize(filepath) / (1024 * 1024)
        print(f"  {filename:40s} {size_mb:>8.2f} MB")
    
    print("-" * 60)
    print()
    print("?? SUCCESS! Your ONNX model is ready!")
    print()
    print("Next steps:")
    print("  1. ? Model downloaded to models/all-MiniLM-L6-v2.onnx")
    print("  2. ? appsettings.json already configured for ONNX")
    print("  3. ??  Start your .NET app (F5 in Visual Studio)")
    print("  4. ?? Test search with maximum accuracy!")
    print()
    
except Exception as e:
    print(f"? Error: {e}")
    print()
    print("Troubleshooting:")
    print("  1. Make sure you have internet connection")
    print("  2. Install packages: pip install optimum sentence-transformers torch onnx")
    print("  3. Try running with: python -u download_onnx_model.py")
    print()

input("Press Enter to exit...")
