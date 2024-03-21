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
        const response = await axiosInstance.get(`/api/Document/GetDocumentMetadata?id=${id}`);
        return response.data;
    } catch (error) {
        handleError(error);
    }
};

export const uploadDocument = async (documentFile, title, edges = []) => {
    try {
        const formData = new FormData();
        formData.append('document', documentFile);
        formData.append('uploadDocumentDTO.title', title);

        // Append Edges
        edges.forEach((edge, index) => {
            if (edge.label.toLowerCase().includes('tag')) {
                formData.append(`uploadDocumentDTO.childEdges[${index}].label`, edge.label);
                formData.append(`uploadDocumentDTO.childEdges[${index}].value`, edge.value);
            } else {
                formData.append(`uploadDocumentDTO.parentEdges[${index}].label`, edge.label);
                formData.append(`uploadDocumentDTO.parentEdges[${index}].value`, edge.value);
            }
        });

        const response = await axiosInstance.post('/api/Document/UploadDocument', formData, {
            headers: {
                'Content-Type': 'multipart/form-data'
            }
        });

        if (response.status === 200) {
            const uuid = response.data.uuid;
            return `Upload completed. UUID: ${uuid}`;
        } else {
            throw new Error('Upload failed');
        }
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

const testresponse = [
    { title: 'This is a test 1', text: 'This is the description of test 1' },
    { title: 'This is a test 2', text: 'This is the description of test 2' },
    { title: 'This is a test 3', text: 'This is the description of test 3' },
    { title: 'This is a test 4', text: 'This is the description of test 4' },
    { title: 'This is a test 5', text: 'This is the description of test 5' },
];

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

// Sample data for document properties
const documentProperties = [
    { value: 'property1', label: 'Property 1' },
    { value: 'property2', label: 'Property 2' },
    { value: 'property3', label: 'Property 3' },
    { value: 'property4', label: 'Property 4' },
    { value: 'property5', label: 'Property 5' },
];

// Simulate fetching document properties from the server
export const getDocumentProperties = () => {
    return new Promise((resolve) => {
        setTimeout(() => {
            resolve(documentProperties);
        }, 500);
    });
};

// Simulate searching document properties based on query
export const searchDocumentProperties = (query) => {
    return new Promise((resolve) => {
        const filteredProperties = documentProperties.filter(property =>
            property.label.toLowerCase().includes(query.toLowerCase())
        );
        setTimeout(() => {
            resolve(filteredProperties);
        }, 300);
    });
};

// Simulate validating document property
export const validateDocumentProperty = (property) => {
    return new Promise((resolve) => {
        // Simulate server-side validation (e.g., check if property exists in database)
        const isValid = !!property;
        setTimeout(() => {
            resolve(isValid);
        }, 300);
    });
};

export const getTags = async (label) => {
    try {
        const response = await axiosInstance.get(`/api/Metadataentity/SearchMetadataEntitiesById?label=${label}`);
        return response.data;
    } catch (error) {
        handleError(error);
    }
};



export const getLabels = async (label = '') => {

    try {
        const response = await axiosInstance.get(`/api/MetadataEntity/SearchEntityLabels`, label);
        return response.data;
    } catch (error) {
        handleError(error);
    }

}

export const createMetadataEntity = async (metadata) => {
    try {
        const response = await axiosInstance.post('/api/MetadataEntity/CreateMetadataEntity', metadata);
        return response.data;
    } catch (error) {
        handleError(error);
    }
};

// Simulate creating a new document property
export const createDocumentProperty = (property) => {
    return new Promise((resolve) => {
        // Simulate server-side creation of the property (e.g., save to database)
        setTimeout(() => {
            // In a real API, you might return the newly created property or an ID
            resolve(property);
        }, 500);
    });
};