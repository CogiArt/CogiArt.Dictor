// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

/**
 * The sections of Dictor's own settings and profile as the frame names them to the house (one settings page for all apps): each one
 * is a page of Dictor and the element it scrolls to. Without a house nothing of this shows. The ids must differ from the page ids.
 */
import {
  PROFILE_SECURITY_SECTION,
  PROFILE_SENDER_SECTION,
  SETTINGS_AI_SECTION,
  SETTINGS_CONNECTIONS_SECTION,
  SETTINGS_SPEECH_SECTION,
} from '../../../domain/constants/settings-sections.constants';
import { PROFILE_URL, SETTINGS_URL } from '../../../domain/constants/app-paths.constants';

export const FRAME_SETTINGS_SECTIONS = [
  { id: 'ai', labelKey: 'settings.ai-section', path: SETTINGS_URL, fragment: SETTINGS_AI_SECTION },
  { id: 'connections', labelKey: 'settings.mcp.title', path: SETTINGS_URL, fragment: SETTINGS_CONNECTIONS_SECTION },
  { id: 'speech', labelKey: 'settings.speech-section', path: SETTINGS_URL, fragment: SETTINGS_SPEECH_SECTION },
  { id: 'sender', labelKey: 'settings.profile-title', path: PROFILE_URL, fragment: PROFILE_SENDER_SECTION },
  { id: 'security', labelKey: 'settings.security.title', path: PROFILE_URL, fragment: PROFILE_SECURITY_SECTION },
] as const;
