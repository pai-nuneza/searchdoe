# ?? Training Data Management Guide

## ? What Changed

Your training data is now in a **separate JSON file** for easy management!

### Before (Hardcoded):
```csharp
// Had to edit C# code to add training data
var trainingData = new List<TextInput>
{
    new TextInput { Text = "..." },
    // 100+ lines of hardcoded data
};
```

### After (JSON File):
```json
{
  "trainingData": [
    {
      "category": "Your Custom Category",
      "samples": [
        "your custom training text here"
      ]
    }
  ]
}
```

---

## ?? File Location

```
SemanticSearchAPI/
??? training-data.json  ? Edit this file to add/modify training data
??? Embedding/
    ??? AdvancedLocalEmbeddingProvider.cs  ? Loads from JSON automatically
```

---

## ?? How to Add New Training Data

### Option 1: Add to Existing Category

Edit `training-data.json`:

```json
{
  "trainingData": [
    {
      "category": "Movies & Entertainment",
      "samples": [
        "movie film cinema theater",
        "YOUR NEW SAMPLE HERE"  ? Add your new training text
      ]
    }
  ]
}
```

### Option 2: Add New Category

```json
{
  "trainingData": [
    {
      "category": "Your New Category",
      "samples": [
        "sample one with related words",
        "sample two with more context",
        "sample three with domain terms"
      ]
    }
  ]
}
```

---

## ?? Best Practices for Training Data

### 1. Group Related Terms
```json
{
  "category": "Web Development",
  "samples": [
    "HTML CSS JavaScript frontend web design responsive layout",
    "React Angular Vue component state props hooks framework",
    "Node.js Express server backend middleware routing API"
  ]
}
```

### 2. Include Variations and Synonyms
```json
{
  "category": "Automobiles",
  "samples": [
    "car vehicle automobile auto sedan SUV truck van",
    "engine motor horsepower cylinder combustion electric hybrid",
    "drive driving driver license road highway street parking"
  ]
}
```

### 3. Add Domain-Specific Terms
```json
{
  "category": "Medical",
  "samples": [
    "cardiology heart cardiovascular artery vein blood pressure pulse",
    "neurology brain nervous system neurons synapse cognitive memory",
    "orthopedics bone joint muscle ligament tendon fracture surgery"
  ]
}
```

### 4. Balance Your Categories
- ? Each category should have 5-10 samples
- ? Each sample should have 5-15 related terms
- ? Mix common and specific terms

---

## ?? Current Categories

Your `training-data.json` includes:

1. **Movies & Entertainment** (8 samples)
2. **Superhero / Marvel / DC** (13 samples)
3. **Family / Animated Movies** (10 samples)
4. **Technology & Programming** (10 samples)
5. **Machine Learning & AI** (10 samples)
6. **Nature & Animals** (7 samples)
7. **Space & Science** (5 samples)
8. **Sports** (4 samples)
9. **Food & Cooking** (5 samples)
10. **Music** (6 samples)
11. **Education** (5 samples)
12. **Business** (5 samples)
13. **Health & Medicine** (5 samples)
14. **Travel & Geography** (6 samples)

**Total:** ~100 samples

---

## ? How It Works

### Loading Process

```
App starts
    ?
First embedding request
    ?
Load training-data.json
    ?
Parse JSON ? List of samples
    ?
Train ML.NET model
    ?
Build vocabulary & IDF weights
    ?
Ready to generate embeddings!
```

### Fallback Safety

If `training-data.json` is missing or invalid:
- ? App logs a warning
- ? Uses minimal fallback data (5 samples)
- ? App continues to work

**Your app won't crash if the JSON file has issues!**

---

## ?? Testing Your Changes

### After Adding New Training Data:

**1. Save your changes to `training-data.json`**

**2. Restart your app**
```sh
Stop app (Shift+F5)
Start app (F5)
```

**3. Check console logs**
```
Loaded 105 training samples from training-data.json  ? Your new count!
Loaded 15 categories from training-data.json
? ML.NET model initialized with 384D embeddings
```

**4. Test search with new terms**
```sh
POST /api/search
{
  "query": "your new domain terms",
  "topK": 5
}
```

---

## ?? Example: Adding E-commerce Category

### Edit `training-data.json`:

```json
{
  "trainingData": [
    {
      "category": "E-commerce",
      "samples": [
        "shopping cart checkout payment credit card transaction purchase",
        "product catalog inventory stock SKU barcode pricing discount",
        "shipping delivery tracking courier package parcel logistics",
        "customer order receipt invoice billing payment gateway",
        "marketplace seller buyer vendor merchant storefront platform",
        "wishlist favorites compare product review rating stars",
        "promotion sale coupon voucher deal offer discount code"
      ]
    }
  ]
}
```

**Now your search will understand e-commerce terms!**

```sh
POST /api/search
{
  "query": "online shopping payment",
  "topK": 5
}
# Will find documents about e-commerce, transactions, etc.
```

---

## ?? Tips for Better Training Data

### DO:
? Use relevant domain vocabulary
? Include synonyms and variations
? Group semantically related terms
? Add specific examples (brand names, products, etc.)
? Keep samples focused on one concept

### DON'T:
? Mix unrelated concepts in one sample
? Use complete sentences (unless testing sentence matching)
? Duplicate the same terms across many samples
? Make samples too short (< 3 words)
? Make samples too long (> 20 words)

---

## ?? JSON Format Reference

### Basic Structure
```json
{
  "trainingData": [
    {
      "category": "Category Name",
      "samples": [
        "sample text one",
        "sample text two"
      ]
    }
  ]
}
```

### Multiple Categories
```json
{
  "trainingData": [
    {
      "category": "Category 1",
      "samples": ["sample 1", "sample 2"]
    },
    {
      "category": "Category 2",
      "samples": ["sample 3", "sample 4"]
    }
  ]
}
```

### Validation Rules
- ? Valid JSON syntax
- ? Root object has `trainingData` array
- ? Each category has `category` string
- ? Each category has `samples` array
- ? Samples are non-empty strings

---

## ?? Troubleshooting

### Problem: "training-data.json not found"

**Solution:**
1. Make sure file exists in `SemanticSearchAPI/` folder
2. Check file is being copied to output (should be in `.csproj`)
3. Restart Visual Studio and rebuild

### Problem: "Invalid training-data.json format"

**Solution:**
1. Validate JSON syntax: https://jsonlint.com/
2. Check structure matches the format above
3. Look at console logs for specific error

### Problem: Changes not applied

**Solution:**
1. Stop app completely (Shift+F5)
2. Rebuild solution (Ctrl+Shift+B)
3. Start app again (F5)
4. Model rebuilds with new data

---

## ?? Advanced: Custom Domain Example

### Healthcare Application:

```json
{
  "trainingData": [
    {
      "category": "Symptoms",
      "samples": [
        "fever temperature chills sweating hot cold flu",
        "cough coughing throat sore respiratory breathing",
        "pain ache headache migraine chronic acute severe",
        "fatigue tired exhausted weak energy sleepy drowsy",
        "nausea vomit vomiting sick stomach gastric digestive"
      ]
    },
    {
      "category": "Treatments",
      "samples": [
        "medication medicine drug prescription tablet pill capsule",
        "therapy physical occupational speech rehabilitation exercise",
        "surgery operation procedure surgical anesthesia recovery",
        "vaccination vaccine immunization shot injection preventive"
      ]
    },
    {
      "category": "Medical Specialties",
      "samples": [
        "cardiology heart cardiac cardiovascular cardiologist",
        "neurology neurological brain nervous neurologist",
        "orthopedics orthopedic bone joint muscle skeletal",
        "pediatrics pediatric children child infant baby"
      ]
    }
  ]
}
```

**Result:** Your search understands medical terminology!

---

## ? Summary

**What you can do now:**

1. ? **Edit `training-data.json`** to add new categories
2. ? **Add samples** to existing categories
3. ? **Customize** vocabulary for your domain
4. ? **No code changes** needed!
5. ? **Just restart** app to apply changes

**Benefits:**

- ?? Easy to maintain
- ?? Non-programmers can edit
- ?? Version control friendly (JSON diffs)
- ?? No recompilation needed
- ?? Fallback safety built-in

---

## ?? Next Steps

1. **Review current categories** in `training-data.json`
2. **Add your domain-specific terms** as needed
3. **Test with your actual documents**
4. **Iterate and improve** based on search results

**The more relevant your training data, the better your semantic search! ??**
