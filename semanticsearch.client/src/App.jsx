import './App.css';
import React from 'react';
import { BrowserRouter as Router, Route, Routes } from 'react-router-dom';
import SplashPage from './components/SplashPage';
import NavBar from './components/NavBar';
import UploadPage from './components/UploadPage';
import DetailsPage from './components/DetailsPage';
import TagsPage from './components/TagsPage';

function App() {
    return (
        <Router>
            <NavBar />
            <Routes>
                <Route path="/Upload" element={<UploadPage />} />
                <Route path="/" element={<SplashPage />} />
                <Route path="/Details" element={<DetailsPage />} />
                <Route path="/Tags" element={<TagsPage />} />
            </Routes>
        </Router>
    );
}

export default App;