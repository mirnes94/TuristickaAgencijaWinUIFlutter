class AppConfig {
  static String get baseUrl {
    const url = String.fromEnvironment('baseUrl', defaultValue: 'http://localhost:5000/');
    return url.endsWith('/') ? url : '$url/';
  }
}
