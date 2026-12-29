import {
  BrowserCacheLocation,
  EventType,
  InteractionRequiredAuthError,
  PublicClientApplication,
  type AuthenticationResult,
  type Configuration,
} from '@azure/msal-browser';
import type { AuthConfig } from '../config';
import type { TokenProvider } from '../api/client';

export function buildMsalConfiguration(auth: AuthConfig): Configuration {
  return {
    auth: {
      clientId: auth.clientId,
      authority: auth.authority,
      redirectUri: auth.redirectUri,
      postLogoutRedirectUri: auth.redirectUri,
      navigateToLoginRequestUrl: true,
    },
    cache: {
      // Tokens live only for the browser tab session, never in localStorage.
      cacheLocation: BrowserCacheLocation.SessionStorage,
    },
  };
}

export async function createMsalInstance(auth: AuthConfig): Promise<PublicClientApplication> {
  const instance = new PublicClientApplication(buildMsalConfiguration(auth));
  await instance.initialize();

  instance.addEventCallback((event) => {
    if (
      (event.eventType === EventType.LOGIN_SUCCESS || event.eventType === EventType.ACQUIRE_TOKEN_SUCCESS) &&
      event.payload
    ) {
      const result = event.payload as AuthenticationResult;
      if (result.account) {
        instance.setActiveAccount(result.account);
      }
    }
  });

  const redirectResult = await instance.handleRedirectPromise();
  if (redirectResult?.account) {
    instance.setActiveAccount(redirectResult.account);
  } else if (!instance.getActiveAccount()) {
    const [firstAccount] = instance.getAllAccounts();
    if (firstAccount) {
      instance.setActiveAccount(firstAccount);
    }
  }

  return instance;
}

export function createMsalTokenProvider(instance: PublicClientApplication, scope: string): TokenProvider {
  const scopes = [scope];

  return async ({ forceRefresh = false } = {}) => {
    const account = instance.getActiveAccount();
    if (!account) {
      await instance.loginRedirect({ scopes });
      throw new Error('Redirecting to sign in.');
    }

    try {
      const result = await instance.acquireTokenSilent({ scopes, account, forceRefresh });
      return result.accessToken;
    } catch (error) {
      if (error instanceof InteractionRequiredAuthError) {
        await instance.acquireTokenRedirect({ scopes, account });
      }
      throw error;
    }
  };
}
