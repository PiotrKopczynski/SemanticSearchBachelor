import React, { useState } from 'react';
import CreatePage from './Upload/CreatePage';
import UploadPDF from './Upload/UploadPDF';
import UploadImage from './Upload/UploadImage';

const UploadPage = () => {
    const [activeTab, setActiveTab] = useState('create');

    const handleTabChange = (tab) => {
        setActiveTab(tab);
    };

    return (
        <div>
            <h1>Upload Page</h1>
            <div>
                <button
                    style={{ backgroundColor: activeTab === 'create' ? '#1a1a1a' : 'rgba(0, 0, 0, 0.1)', color: activeTab === 'create' ? '#fff' : '#CCCCCC' }}
                    onClick={() => handleTabChange('create')}
                >
                    Create Document
                </button>
                <button
                    style={{ backgroundColor: activeTab === 'pdf' ? '#1a1a1a' : 'rgba(0, 0, 0, 0.1)', color: activeTab === 'pdf' ? '#fff' : '#CCCCCC' }}
                    onClick={() => handleTabChange('pdf')}
                >
                    Upload PDF
                </button>
                <button
                    style={{ backgroundColor: activeTab === 'image' ? '#1a1a1a' : 'rgba(0, 0, 0, 0.1)', color: activeTab === 'image' ? '#fff' : '#CCCCCC' }}
                    onClick={() => handleTabChange('image')}
                >
                    Upload Image
                </button>
            </div>
            {activeTab === 'create' && <CreatePage />}
            {activeTab === 'pdf' && <UploadPDF />}
            {activeTab === 'image' && <UploadImage />}
        </div>
    );
};

export default UploadPage;
