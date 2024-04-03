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

export const getDocumentTest = async () => {
    return {
        "documentProperties": [
            {
                "id": "9bcb2b2a-cd3e-4ef3-80d9-ee2d01b90789",
                "label": "document",
                "isTextDocument": ["False"],
                "title": ["My Document"],
                "lastUpdatedTimestamp": ["2024-03-19T10:55:49.0230521Z"],
                "creationTimestamp": ["2024-03-19T10:55:49.0230893Z"],
                "versionId": ["d1775875-a37b-491c-9c54-a257dcb7bb46"],
                "version": ["1"],
                "previousVersionId": [""],
                "nextVersionId": [""],
                "isDepreciated": ["False"],
                "depreciationDate": [""],
                "creationDate": ["03-19"]
            }
        ],
        "documentRelations": [
            {
                "label": "documentTag",
                "id": "1c984748-677b-4203-a44a-e3e7eaeaf759",
                "name": "salgskontrakt"
            },
            {
                "label": "business",
                "id": "0e399535-c640-41e3-86da-a8bf9984b24f",
                "name": "evidi"
            }
        ]
    };
};

export const getDocumentFile = async (id) => {
    try {
        const response = await axiosInstance.get(`/api/Document/GetDocumentFile?id=${id}`);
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
        let childindex = 0;
        let parentindex = 0;

        // Append Edges
        edges.forEach((edge, index) => {
            if (edge.label.toLowerCase().includes('tag')) {
                formData.append(`uploadDocumentDTO.childEdges[${childindex}].ChildLabel`, edge.label);
                formData.append(`uploadDocumentDTO.childEdges[${childindex}].ChildId`, edge.value);
                childindex = childindex + 1;
            } else {
                formData.append(`uploadDocumentDTO.parentEdges[${parentindex}].ParentLabel`, edge.label);
                formData.append(`uploadDocumentDTO.parentEdges[${parentindex}].ParentId`, edge.value);
                parentindex= parentindex + 1;
            }
        });

        const response = await axiosInstance.post('/api/Document/UploadDocument', formData, {
            headers: {
                'Content-Type': 'multipart/form-data'
            }
        });

        if (response.status === 200) {
            const uuid = response.data;
            return uuid;
        } else {
            throw new Error('Upload failed');
        }
    } catch (error) {
        handleError(error);
    }
};

export const updateDocument = async (id, updatedData) => {
    try {
        const response = await axiosInstance.patch(`/api/Document/UpdateDocumentFile?id=${id}`, updatedData);
        return response.data;
    } catch (error) {
        handleError(error);
    }
};

export const deleteDocument = async (id) => {
    try {
        const response = await axiosInstance.delete(`/api/Document/DeleteDocument?documentId=${id}`);
        return response.data;
    } catch (error) {
        handleError(error);
    }
};

export const generatePDF = async (id) => {
    try {
        const response = await axiosInstance.delete(`/api/Document/GeneratePdf?id=${id}`);
        return response.data;
    } catch (error) {
        handleError(error);
    }
};

//MetadataEntity Endpoints

export const getTags = async (label) => {
    try {
        const response = await axiosInstance.get(`/api/MetadataEntity/SearchMetadataEntityByName?label=${label}`);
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

const testresponse = [
    { title: 'This is a test 1', initialText: 'This is the description of test 1', id: '1' },
    { title: 'This is a test 2', initialText: 'This is the description of test 2', id: '2' },
    { title: 'This is a test 3', initialText: 'This is the description of test 3', id: '3' },
    { title: 'This is a test 4', initialText: 'This is the description of test 4', id: '4' },
    { title: 'This is a test 5', initialText: 'This is the description of test 5', id: '5' },
];

// Search Endpoints
export const searchDocuments = async (searchString) => {
    try {
        const response = await axiosInstance.post(`/api/Document/SearchDocuments?searchString=${searchString}`);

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