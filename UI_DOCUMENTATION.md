# Semantic Search API - UI Documentation

## Overview
This API provides semantic search capabilities using Hugging Face embeddings with a modern, mobile-responsive web interface featuring full CRUD operations.

## Navigation Structure

The application has a unified navigation bar with three main sections:

### 1. **Search** (`index.html`)
The main search interface where users can:
- Enter search queries to find semantically similar documents
- Adjust the number of results (Top K: 1-20)
- View search results with similarity scores and percentages
- See document details including ID, title, content, and embedding dimensions

**Features:**
- Real-time semantic search using vector similarity
- Similarity percentage display (0-100%)
- Mobile-responsive design
- Gradient UI with Bootstrap 5

### 2. **Records** (`records.html`)
Complete document management with full CRUD operations:

#### **Add New Document**
- Create new documents with title and content
- Automatically generates embeddings using Hugging Face
- Shows embedding dimension after creation
- Form validation

#### **View All Documents**
- Displays all documents in a card-based layout
- Shows document ID, title, content
- Displays embedding status and dimensions
- Auto-refreshes after operations

#### **Edit Documents**
- Modal-based editing interface
- Update title and content
- Re-generates embeddings automatically
- Validates input before saving

#### **Delete Documents**
- Delete individual documents
- Confirmation prompt for safety
- Auto-refreshes list after deletion

#### **Reseed Database**
- Quick button to reset database with sample data
- Clears all existing documents
- Useful for testing and demos
- Includes confirmation prompt

### 3. **Diagnostics** (`diagnostics.html`)
Testing and system information dashboard:

#### **About Section**
- Explains Hugging Face embeddings integration
- Shows technology stack (.NET 8 + Entity Framework)
- Displays vector dimensions (384D)
- Embedding provider information

#### **Test Embedding Generation**
- Enter any custom text
- Generate real-time embeddings
- View embedding dimension
- See first 10 vector values
- Test the Hugging Face API directly

#### **Embedding Statistics**
- View detailed statistics about all document embeddings
- See which embeddings are real vs. fake
- Check embedding dimensions for each document
- Summary of total documents and embedding coverage
- Sortable table view

## API Endpoints

### Search
- `POST /api/search` - Perform semantic search
  - Body: `{ "query": "string", "topK": number }`
  - Returns: Array of search results with similarity scores

### Document Management (CRUD)
- `GET /api/diagnostics/documents` - Get all documents
- `GET /api/diagnostics/documents/{id}` - Get specific document
- `POST /api/diagnostics/documents` - Create new document
  - Body: `{ "title": "string", "content": "string" }`
- `PUT /api/diagnostics/documents/{id}` - Update document
  - Body: `{ "title": "string", "content": "string" }`
- `DELETE /api/diagnostics/documents/{id}` - Delete document

### Diagnostics
- `GET /api/diagnostics/embeddings` - Get embedding statistics
- `POST /api/diagnostics/test-embedding` - Test embedding generation
  - Body: `"text string"`
- `POST /api/diagnostics/reseed` - Reseed the database

## Design Features

### Navigation
- **Unified Navbar**: Consistent navigation across all pages
- **Active States**: Current page highlighted
- **Mobile Responsive**: Hamburger menu on small screens
- **Bootstrap Icons**: Visual indicators for each section

### Mobile Responsive
- Bootstrap 5 grid system
- Responsive cards and layouts
- Works on phones, tablets, and desktops
- Touch-friendly buttons and forms

### Visual Design
- **Gradient backgrounds**: #667eea to #764ba2
- **Smooth animations**: Hover effects and transitions
- **Bootstrap Icons**: Enhanced user experience
- **Color-coded badges**: Status indicators (success/warning/info)
- **Card-based layouts**: Clean, organized content

### User Experience
- **Loading states**: Spinners for async operations
- **Error handling**: User-friendly error messages
- **Confirmation dialogs**: For destructive actions (delete, reseed)
- **Auto-refresh**: After database operations
- **Form validation**: Client-side validation
- **Toast notifications**: Success/error feedback

## Usage

1. **Start the API**
   ```bash
   dotnet run
   ```

2. **Access the Application**
   - Search: `http://localhost:5000/index.html`
   - Records: `http://localhost:5000/records.html`
   - Diagnostics: `http://localhost:5000/diagnostics.html`

3. **Demo Workflow**

   **Setup:**
   - Go to Records page
   - Click "Reseed" to populate sample data
   - View all documents loaded

   **Create Document:**
   - Fill in title and content in the "Add New Document" form
   - Click "Add Document"
   - See new document appear in the list with embedding

   **Search:**
   - Go to Search page
   - Enter a query like "machine learning" or "cooking"
   - See semantically similar results ranked by relevance

   **Edit Document:**
   - Go to Records page
   - Click "Edit" on any document
   - Modify title or content
   - Click "Save Changes"
   - Embedding is automatically regenerated

   **Delete Document:**
   - Click "Delete" on any document
   - Confirm deletion
   - Document is removed from database

   **Test Embeddings:**
   - Go to Diagnostics page
   - Enter custom text in the test area
   - Click "Generate Embedding"
   - View the vector representation

   **View Statistics:**
   - Click "View Embedding Statistics"
   - See table of all embeddings
   - Check real vs. fake embeddings

## Technologies Used

### Frontend
- **HTML5, CSS3, JavaScript**
- **Bootstrap 5**: Responsive framework
- **Bootstrap Icons**: Icon library
- **Fetch API**: AJAX requests

### Backend
- **.NET 8**: Application framework
- **ASP.NET Core**: Web API
- **Entity Framework Core**: ORM
- **SQL Server**: Database (configurable)

### AI/ML
- **Hugging Face Embeddings**: Text vectorization
- **Cosine Similarity**: Vector comparison algorithm

## Key Features

? **Full CRUD Operations**: Create, Read, Update, Delete documents
? **Automatic Embedding Generation**: On create and update
? **Semantic Search**: AI-powered similarity search
? **Mobile-Responsive Design**: Works on all devices
? **Real-time Testing**: Test embeddings with custom text
? **Database Management**: Easy reseed functionality
? **Professional UI**: Clean, modern Bootstrap interface
? **Error Handling**: Comprehensive error messages
? **Loading States**: Visual feedback for async operations
? **Unified Navigation**: Consistent experience across pages

## Notes

- **Embedding Regeneration**: When you edit a document, the embedding is automatically regenerated based on the new title and content
- **Fake vs Real Embeddings**: The system uses real Hugging Face embeddings when available, but falls back to fake embeddings (384D) if the API is unavailable
- **Database Persistence**: All changes are persisted to the database
- **Reseed Safety**: Reseed operation includes confirmation to prevent accidental data loss
- **Hot Reload**: You may need to stop and restart the application to see code changes
