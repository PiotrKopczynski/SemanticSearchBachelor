import React, { useState } from 'react';
import { Form, Button, Alert } from 'react-bootstrap';
import { addDocument } from '../../services/api';
import { useNavigate } from 'react-router-dom';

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

        // Check if any of the fields are empty
        if (!formData.title || !formData.text) {
            setErrorMessage('Error: Please fill in all fields');
            return;
        }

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
            {errorMessage && <Alert variant="danger">{errorMessage}</Alert>}
            <Form onSubmit={handleSubmit}>
                <Form.Group controlId="idOfNewer">
                    <Form.Label>ID of Newer:</Form.Label>
                    <Form.Control
                        type="number"
                        name="idOfNewer"
                        value={formData.idOfNewer}
                        onChange={handleInputChange}
                        className="dark-mode" // Apply dark mode class here
                    />
                </Form.Group>
                <Form.Group controlId="title">
                    <Form.Label>Title:</Form.Label>
                    <Form.Control
                        type="text"
                        name="title"
                        value={formData.title}
                        onChange={handleInputChange}
                        className="dark-mode" // Apply dark mode class here
                    />
                </Form.Group>
                <Form.Group controlId="text">
                    <Form.Label>Text:</Form.Label>
                    <Form.Control
                        as="textarea"
                        name="text"
                        value={formData.text}
                        onChange={handleInputChange}
                        className="dark-mode" // Apply dark mode class here
                    />
                </Form.Group>
                <button type="submit" disabled={loading}>
                    {loading ? 'Uploading...' : 'Submit'}
                </button>
                <button disabled={loading} onClick={handleCancel}>
                    Cancel
                </button>
            </Form>
        </div>
    );
};

export default CreatePage;