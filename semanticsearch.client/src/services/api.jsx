import axios from 'axios';

const BASE_URL = 'https://localhost:7001';

// Axios instance with base URL
const axiosInstance = axios.create({
    baseURL: BASE_URL,
    headers: {
        'Content-Type': 'application/json'
    }
});

// Error handler function
const handleError = (error) => {
    console.error('API Error:', error.message || error.response.data.message);
    throw error;
};

// Document Endpoints
export const getDocument = async (id) => {
    try {
        const response = await axiosInstance.get(`/api/Document/GetDocument?id=${id}`);
        return response.data;
    } catch (error) {
        handleError(error);
    }
};

export const UploadDocument = async (documentFile, uploadDocumentInputDTO) => {
    try {
        const formData = new FormData();
        formData.append('document', documentFile);

        formData.append('uploadDocumentInputDTO', uploadDocumentInputDTO);

        const response = await axiosInstance.post('/api/Document/UploadDocument', formData);

        // Check if response is false
        if (response.data === false) {
            throw new Error('Failed to add document: Response is false');
        }

        return response.data;
    } catch (error) {
        handleError(error);
    }
};

export const updateDocument = async (id, updatedData) => {
    try {
        const response = await axiosInstance.patch(`/api/Document/UpdateDocument?id=${id}`, updatedData);
        return response.data;
    } catch (error) {
        handleError(error);
    }
};

export const deleteDocument = async (id) => {
    try {
        const response = await axiosInstance.delete(`/api/Document/DeleteDocument?id=${id}`);
        return response.data;
    } catch (error) {
        handleError(error);
    }
};

// Image Endpoints
export const getImage = async (id) => {
    try {
        const response = await axiosInstance.get(`/api/Image/GetImage?id=${id}`);
        return response.data;
    } catch (error) {
        handleError(error);
    }
};

export const addImage = async (imageData) => {
    try {
        const formData = new FormData();
        formData.append('image', formData);

        // Send the FormData object to the backend
        const response = await axiosInstance.post('/api/Image/AddImage', formData);
        return response.data;
    } catch (error) {
        handleError(error);
    }
};

export const updateImage = async (id, updatedData) => {
    try {
        const response = await axiosInstance.patch(`/api/Image/UpdateImage?id=${id}`, updatedData);
        return response.data;
    } catch (error) {
        handleError(error);
    }
};

export const deleteImage = async (id) => {
    try {
        const response = await axiosInstance.delete(`/api/Image/DeleteImage?id=${id}`);
        return response.data;
    } catch (error) {
        handleError(error);
    }
};

// Search Endpoint
export const searchDocuments = async (searchString) => {
    try {
        const response = await axiosInstance.get(`/api/Search/SearchDocuments?searchString=${searchString}`);

        if (response.status !== 200) {
            console.log(response.status);
            // Handle non-successful response status here
            return;
        }

        return response.data;
    } catch (error) {
        handleError(error);
    }
};