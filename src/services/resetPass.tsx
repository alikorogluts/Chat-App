import api from "../connection";

type resetPasswordRequest = {
    email: string;
    code: string;
    newPassword: string;
};

type resetPasswordResponse = {
    success: boolean;
    message: string;
};

const resetPassword = async (
    email: string,
    code: string,
    newPassword: string
): Promise<resetPasswordResponse> => {
    const requestBody: resetPasswordRequest = {
        email,
        code,
        newPassword
    };

    const response = await api.put<resetPasswordResponse>(
        "api/Account/ResetPassword",
        requestBody,

    );

    return response.data;
};

export default resetPassword;
