const { postData, getSectionValue, getFieldValue } = require('../../../DFWeb.FR.BootStrap/wwwroot/js/site.js');

const flush = () => new Promise((resolve) => setTimeout(resolve, 0));

describe('field helpers', () => {
  afterEach(() => { document.body.innerHTML = ''; });

  test('getFieldValue returns value when element exists', () => {
    document.body.innerHTML = '<input id="Name" value="abc">';
    expect(getFieldValue('Name')).toBe('abc');
  });

  test('getFieldValue returns null when missing', () => {
    expect(getFieldValue('Missing')).toBeNull();
  });

  test('getSectionValue builds id as fieldName_sectionId', () => {
    document.body.innerHTML = '<input id="Title_5" value="hello">';
    expect(getSectionValue(5, 'Title')).toBe('hello');
  });

  test('getSectionValue returns null when missing', () => {
    expect(getSectionValue(9, 'Title')).toBeNull();
  });
});

describe('postData', () => {
  const originalLocation = window.location;
  let logSpy;
  let debugSpy;

  beforeEach(() => {
    delete window.location;
    window.location = { reload: jest.fn() };
    global.fetch = jest.fn();
    logSpy = jest.spyOn(console, 'log').mockImplementation(() => {});
    debugSpy = jest.spyOn(console, 'debug').mockImplementation(() => {});
  });

  afterEach(() => {
    window.location = originalLocation;
    jest.restoreAllMocks();
    delete global.fetch;
  });

  test('posts JSON and reloads on ok response', async () => {
    global.fetch.mockResolvedValue({ ok: true, text: async () => 'done' });
    postData('/api/x', { a: 1 });
    await flush();

    expect(global.fetch).toHaveBeenCalledWith('/api/x', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json; charset=utf-8' },
      body: JSON.stringify({ a: 1 }),
    });
    expect(logSpy).toHaveBeenCalledWith('postData:/api/x => {"a":1}');
    expect(debugSpy).toHaveBeenCalledWith('PostData[OK]:done');
    expect(window.location.reload).toHaveBeenCalledTimes(1);
  });

  test('logs error and does not reload on non-ok response with text', async () => {
    global.fetch.mockResolvedValue({ ok: false, text: async () => 'bad', statusText: 'Bad Request' });
    postData('/api/x', {});
    await flush();

    expect(window.location.reload).not.toHaveBeenCalled();
    expect(debugSpy).toHaveBeenCalledWith('PostData[ERROR]:Error: bad');
  });

  test('uses statusText when response text is empty', async () => {
    global.fetch.mockResolvedValue({ ok: false, text: async () => '', statusText: 'Server Error' });
    postData('/api/x', {});
    await flush();

    expect(window.location.reload).not.toHaveBeenCalled();
    expect(debugSpy).toHaveBeenCalledWith('PostData[ERROR]:Error: Server Error');
  });

  test('logs error when fetch rejects', async () => {
    global.fetch.mockRejectedValue(new Error('network'));
    postData('/api/x', {});
    await flush();

    expect(window.location.reload).not.toHaveBeenCalled();
    expect(debugSpy).toHaveBeenCalledWith('PostData[ERROR]:Error: network');
  });
});
