import React, { useState } from 'react';
import axios from 'axios';
import { addDocument } from '../services/api';
import { useNav|igate } from 'react-router-dom';

const CreatePage = () => {
    const navigate = useNavigate();
    const [formData, setFormData] = useState({
        idOfNewer: 0,
        title: '',
        text: '',
    });
    const [loading, setLoading] = useState(false);
    const [errorMessage, setErrorMessage] = useState('');

    const handleInputChange = (e) => {
        const { name, value } = e.target;
        setFormData({
            ...formData,
            [name]: value,
        });
    };

    const handleSubmit = async (e) => {
        e.preventDefault();

        try {
            setLoading(true); // Set loading to true before making the request

            const response = await addDocument(formData);

            if (response.data === false) {
                console.error('Error: Object not created successfully');
                setErrorMessage('Error: Object not created successfully');
            } else {
                console.log('Response:', response.data);
                navigate('/');
            }
        } catch (error) {
            console.error('Error:', error);
            // Handle other errors here
            setErrorMessage('Error: Something went wrong');
        } finally {
            setLoading(false); // Set loading to false after the request is complete
        }
    };

    const handleCancel = () => {
        console.log('Object creaton cancelled');
        navigate(-1);
    }

    return (
        <div>
            <h1>Create Document</h1>
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            <form onSubmit={handleSubmit}>
                <div>
                    <label htmlFor="idOfNewer">ID of Newer:</label>
                    <input
                        type="number"
                        id="idOfNewer"
                        name="idOfNewer"
                        value={formData.idOfNewer}
                        onChange={handleInputChange}
                    />
                </div>
                <div>
                    <label htmlFor="title">Title:</label>
                    <input
                        type="text"
                        id="title"
                        name="title"
                        value={formData.title}
                        onChange={handleInputChange}
                    />
                </div>
                <div>
                    <label htmlFor="text">Text:</label>
                    <textarea
                        id="text"
                        name="text"
                        value={formData.text}
                        onChange={handleInputChange}
                    />
                </div>
                <button type="submit" disabled={loading}>
                    {loading ? 'Uploading...' : 'Submit'}
                </button>
                <button type="button" disabled={loading} onClick={handleCancel}>
                    Cancel
                </button>
            </form>
        </div>
    );
};

export default CreatePage;