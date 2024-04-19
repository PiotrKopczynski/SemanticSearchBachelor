import axios from 'axios';

const BASE_URL = import.meta.env.VITE_APP_BASE_URL;

// Axios instance with base URL
const axiosInstance = axios.create({
    baseURL: BASE_URL,
    headers: {
        'Content-Type': 'application/json'
    }
});

// Error handler function
const handleError = (error) => {
    if (error.response && error.response.data) {
        console.error('API Error Q1:', error.response.data || error.message);
        throw error.response.data;
    } else if (error.response && error.response.data.message) {
        console.error('API Error Q2:', error.response.data.message || error.message);
        throw error.response.data.message;
    } else {
        console.error('API Error Q3:', error.message || 'Unknown error occurred');
        throw error;
    }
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
        const response = await axiosInstance.get(`/api/Document/GetDocumentFile?id=${id}`, { responseType: 'blob' });

        // Extract the content type from the response headers
        const contentType = response.headers['content-type'];

        // Create a Blob object from the response data
        const blob = new Blob([response.data], { type: contentType });

        // Return an object containing the blob and its content type
        return { blob, contentType };
    } catch (error) {
        // Handle errors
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
        const response = await axiosInstance.delete(`/api/Document/DeleteDocumentVersion?documentId=${id}`);
        return response;
    } catch (error) {
        handleError(error);
    }
};

export const generatePDF = async (id) => {
    try {
        // Make a GET request to fetch the PDF file, specifying responseType as 'blob'
        const response = await axiosInstance.get(`/api/Document/GeneratePDF?id=${id}`, {
            responseType: 'blob'
        });

        // Create a Blob from the octet-stream data received in the response
        const pdfBlob = new Blob([response.data], { type: 'application/pdf' });

        // Return the URL of the PDF file
        return pdfBlob;
    } catch (error) {
        // Handle errors using the handleError function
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

// Search Endpoint
export const searchDocuments = async (searchString, searchCriteria, pageNumber) => {
    try {
        // Construct the URL with searchString and optionally pageNumber
        let url = `/api/Document/SearchDocuments?searchString=${searchString}`;
        if (pageNumber !== undefined) {
            url += `&pageNumber=${pageNumber}`;
        }

        // Create the request body object
        const requestBody = convertSearchCriteria(searchCriteria);

        // Send the request with or without the request body
        console.log("Searched with this:", requestBody);
        const response = await axiosInstance.post(url, requestBody);

        // Check if the response status is 200
        if (response.status !== 200) {
            // Handle non-successful response status here
            throw new Error(response.status);
        }

        // Return the response data
        return response.data;
    } catch (error) {
        handleError(error);
    }
};

const convertSearchCriteria = (criteriaArray) => {
    const requestBody = {
        relatedVertices: [],
        documentPropertyFilters: {},
        tagIds: []
    };

    console.log("converting array:", criteriaArray);
    if (!criteriaArray) {
        return undefined;
    }

    criteriaArray.forEach(criteria => {
        for (const key in criteria) {
            switch (key) {
                case 'locations':
                    const locations = Array.isArray(criteria.locations) ? criteria.locations : [criteria.locations];
                    locations.forEach(location => {
                        requestBody.relatedVertices.push({ label: 'location', id: location });
                    });
                    break;
                case 'businesses':
                    const businesses = Array.isArray(criteria.businesses) ? criteria.businesses : [criteria.businesses];
                    businesses.forEach(business => {
                        requestBody.relatedVertices.push({ label: 'business', id: business });
                    });
                    break;
                case 'documentTags':
                    const documentTags = Array.isArray(criteria.documentTags) ? criteria.documentTags : [criteria.documentTags];
                    documentTags.forEach(tag => {
                        requestBody.tagIds.push(tag);
                    });
                    break;
                case 'imageDocOnly':
                    if (requestBody.documentPropertyFilters.isTextDocument === undefined) {
                        if (criteria.imageDocOnly) { requestBody.documentPropertyFilters.isTextDocument = false }
                    } else {
                        requestBody.documentPropertyFilters.isTextDocument = undefined;
                    }
                    break;
                case 'textDocOnly':
                    if (requestBody.documentPropertyFilters.isTextDocument === undefined) {
                        if (criteria.textDocOnly) { requestBody.documentPropertyFilters.isTextDocument = true }
                    } else {
                        requestBody.documentPropertyFilters.isTextDocument = undefined;
                    }
                    break;
                case 'isDepreciated':
                    if (criteria.isDepreciated == true) {
                        requestBody.documentPropertyFilters.isDepreciated = true;
                    }
                    break;
                case 'fromDate':
                    if (criteria.fromDate !== '') {
                        requestBody.fromDate = criteria.fromDate;
                    }
                    break;
                case 'toDate':
                    if (criteria.toDate !== '') {
                        requestBody.toDate = criteria.toDate;
                    }
                    break;
                default:
                    break;
            }
        }
    });

    return requestBody;
};





