class AppConfig {
  static String get baseUrl {
    const url = String.fromEnvironment('baseUrl', defaultValue: 'http://10.0.2.2:5000/');
    return url.endsWith('/') ? url : '$url/';
  }
}
