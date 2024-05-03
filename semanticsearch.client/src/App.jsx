import './App.css';
import React from 'react';
import { BrowserRouter as Router, Route, Routes } from 'react-router-dom';
import NavBar from '@modules/NavBar';
import SplashPage from '@pages/SplashPage';
import UploadPage from '@pages/UploadPage';
import DetailsPage from '@pages/DetailsPage';
import TagsPage from '@pages/TagsPage';
import SearchResultPage from '@pages/SearchResultPage'
import PDFPage from '@pages/PDFPage'
import EditPage from '@pages/EditPage'

function App() {
    return (
        <Router>
            <NavBar />
            <Routes>
                <Route path="/Upload" element={<UploadPage />} />
                <Route path="/" element={<SplashPage />} />
                <Route path="/Details" element={<DetailsPage />} />
                <Route path="/Properties" element={<TagsPage />} />
                <Route path="/Search-results" element={<SearchResultPage />} />
                <Route path="/PDFPage" element={<PDFPage />} />
                <Route path="/Edit" element={<EditPage />} />
            </Routes>
        </Router>
    );
}

export default App;